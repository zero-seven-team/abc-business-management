using System.Data;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Infrastructure.Options;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class DocumentLifecycleService(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    IOutboxService outboxService,
    IOptions<ExpiryAlertsOptions> expiryAlertsOptions,
    ILogger<DocumentLifecycleService> logger) : IDocumentLifecycleService
{
    // Dùng chung khóa advisory với ContractLifecycleService để tránh hai luồng chạy chồng chéo
    private const long LifecycleAdvisoryLockKey = 740202604L;
    private static readonly int[] DefaultThresholdsAsc = [7, 15, 30];

    public async Task<DocumentLifecycleRunResult> RunAsync(
        DateOnly? asOfDate = null,
        bool isManualTrigger = false,
        CancellationToken cancellationToken = default)
    {
        var todayVn = asOfDate ?? dateTimeProvider.TodayVietnam;
        var nowUtc = dateTimeProvider.UtcNow;

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            var lockAcquired = await TryAcquireAdvisoryLockAsync(cancellationToken);
            if (!lockAcquired)
            {
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                logger.LogInformation("Skipped document lifecycle job because another worker holds the advisory lock.");
                return new DocumentLifecycleRunResult
                {
                    EvaluatedDate = todayVn,
                    LockAcquired = false,
                    ExecutedAtUtc = nowUtc
                };
            }
        }

        Guid? actorId = isManualTrigger && currentUserService.IsAuthenticated
            ? currentUserService.UserId
            : null;
        var actorName = isManualTrigger && currentUserService.IsAuthenticated
            ? currentUserService.ActorDisplay
            : AuditActionConstants.SystemActors.BackgroundJobName;
        var actorRole = isManualTrigger && currentUserService.IsAuthenticated
            ? (currentUserService.Role ?? RoleConstants.Admin)
            : AuditActionConstants.SystemActors.BackgroundJobRole;

        var activatedContractCodes = new List<string>();
        var expiredContractCodes = new List<string>();
        var activatedPriceListCodes = new List<string>();
        var supersededPriceListCodes = new List<string>();
        var expiredPriceListCodes = new List<string>();

        // Bước 1: Chuyển trạng thái vòng đời Hợp đồng (Approved -> Active/Expired, Active -> Expired)
        await ProcessContractLifecycleAsync(
            todayVn,
            nowUtc,
            isManualTrigger,
            actorId,
            actorName,
            actorRole,
            activatedContractCodes,
            expiredContractCodes,
            cancellationToken);

        // Bước 2: Chuyển trạng thái vòng đời Bảng giá (Expired trước, sau đó Approved -> Effective kèm Superseded)
        await ProcessPriceListLifecycleAsync(
            todayVn,
            nowUtc,
            isManualTrigger,
            actorId,
            actorName,
            actorRole,
            activatedPriceListCodes,
            supersededPriceListCodes,
            expiredPriceListCodes,
            cancellationToken);

        // Bước 3: Quét cảnh báo sắp hết hạn theo mốc cấu hình (30 / 15 / 7 ngày) với lọc batch chống trùng 23505
        var (expiringContractAlerts, expiringPriceListAlerts) = await ScanExpiryAlertsAsync(
            todayVn,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        logger.LogInformation(
            "Document lifecycle job completed for {Date}: contracts(act={CAct}, exp={CExp}), priceLists(act={PAct}, sup={PSup}, exp={PExp}), alerts(ctr={ACtr}, pl={APl}), manual={Manual}",
            todayVn,
            activatedContractCodes.Count,
            expiredContractCodes.Count,
            activatedPriceListCodes.Count,
            supersededPriceListCodes.Count,
            expiredPriceListCodes.Count,
            expiringContractAlerts,
            expiringPriceListAlerts,
            isManualTrigger);

        return new DocumentLifecycleRunResult
        {
            EvaluatedDate = todayVn,
            LockAcquired = true,
            ActivatedContractCodes = activatedContractCodes,
            ExpiredContractCodes = expiredContractCodes,
            ActivatedPriceListCodes = activatedPriceListCodes,
            SupersededPriceListCodes = supersededPriceListCodes,
            ExpiredPriceListCodes = expiredPriceListCodes,
            ExpiringContractAlertCount = expiringContractAlerts,
            ExpiringPriceListAlertCount = expiringPriceListAlerts,
            ExecutedAtUtc = nowUtc
        };
    }

    public static (int ThresholdDays, string Severity)? ResolveExpiryBucket(
        int daysRemaining,
        IReadOnlyList<int> sortedAscThresholds)
    {
        if (sortedAscThresholds.Count == 0 || daysRemaining < 0 || daysRemaining > sortedAscThresholds[^1])
        {
            return null;
        }

        foreach (var threshold in sortedAscThresholds)
        {
            if (daysRemaining <= threshold)
            {
                var severity = threshold <= 7
                    ? NotificationSeverities.Danger
                    : threshold <= 15
                        ? NotificationSeverities.Warning
                        : NotificationSeverities.Info;
                return (threshold, severity);
            }
        }

        return null;
    }

    public static string BuildExpiryAlertIdempotencyKey(
        string documentTypeCode,
        Guid documentId,
        DateOnly expiryDate,
        int thresholdDays) =>
        $"exp-alert:{documentTypeCode.Trim().ToUpperInvariant()}:{documentId:N}:{expiryDate:yyyyMMdd}:{thresholdDays}d";

    private async Task ProcessContractLifecycleAsync(
        DateOnly todayVn,
        DateTime nowUtc,
        bool isManualTrigger,
        Guid? actorId,
        string actorName,
        string actorRole,
        List<string> activatedCodes,
        List<string> expiredCodes,
        CancellationToken cancellationToken)
    {
        var candidates = await dbContext.Contracts
            .Where(c =>
                (c.Status == ContractStatusConstants.Approved && (c.EffectiveFrom <= todayVn || c.EffectiveTo < todayVn)) ||
                (c.Status == ContractStatusConstants.Active && c.EffectiveTo < todayVn))
            .OrderBy(c => c.ContractCode)
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return;
        }

        var candidateIds = candidates.Select(x => x.Id).ToList();
        var submitterMap = await ResolveLatestSubmittersAsync(DocumentTypeCodes.Contract, candidateIds, cancellationToken);
        var employeeCodeMap = await ResolveEmployeeCodeMapAsync(candidates.Select(x => x.CreatedBy), cancellationToken);

        var candidateKeys = candidates
            .Select(c => c.EffectiveTo < todayVn
                ? $"ctr-expire:{c.Id:N}:{todayVn:yyyyMMdd}"
                : $"ctr-activate:{c.Id:N}:{todayVn:yyyyMMdd}")
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var existingKeys = await LoadExistingOutboxKeysAsync(candidateKeys, cancellationToken);

        foreach (var contract in candidates)
        {
            var previousStatus = contract.Status;
            string targetStatus;
            string auditAction;
            string outboxEventType;
            string idempotencyKey;
            string auditNote;

            if (contract.EffectiveTo < todayVn)
            {
                targetStatus = ContractStatusConstants.Expired;
                auditAction = AuditActionConstants.Actions.AutoExpire;
                outboxEventType = OutboxEventTypes.ContractExpired;
                idempotencyKey = $"ctr-expire:{contract.Id:N}:{todayVn:yyyyMMdd}";
                auditNote = isManualTrigger
                    ? $"Cập nhật hết hạn hợp đồng {contract.ContractCode} (quá ngày kết thúc {contract.EffectiveTo:dd/MM/yyyy}, đánh giá ngày {todayVn:dd/MM/yyyy}) theo yêu cầu quản trị viên."
                    : $"Tự động chuyển hợp đồng {contract.ContractCode} sang Hết hạn do đã quá ngày kết thúc hiệu lực {contract.EffectiveTo:dd/MM/yyyy}.";
                expiredCodes.Add(contract.ContractCode);
            }
            else if (string.Equals(previousStatus, ContractStatusConstants.Approved, StringComparison.OrdinalIgnoreCase) &&
                     contract.EffectiveFrom <= todayVn)
            {
                targetStatus = ContractStatusConstants.Active;
                auditAction = AuditActionConstants.Actions.AutoActivate;
                outboxEventType = OutboxEventTypes.ContractActivated;
                idempotencyKey = $"ctr-activate:{contract.Id:N}:{todayVn:yyyyMMdd}";
                auditNote = isManualTrigger
                    ? $"Kích hoạt hiệu lực hợp đồng {contract.ContractCode} (hiệu lực từ {contract.EffectiveFrom:dd/MM/yyyy}, đánh giá ngày {todayVn:dd/MM/yyyy}) theo yêu cầu quản trị viên."
                    : $"Tự động kích hoạt hợp đồng {contract.ContractCode} sang Đang hiệu lực từ ngày {contract.EffectiveFrom:dd/MM/yyyy}.";
                activatedCodes.Add(contract.ContractCode);
            }
            else
            {
                continue;
            }

            contract.Status = targetStatus;
            contract.UpdatedBy = actorName;
            contract.UpdatedAt = nowUtc;

            var recipientUserId = ResolveRecipientUserId(
                contract.Id,
                contract.CreatedBy,
                submitterMap,
                employeeCodeMap);

            auditLogService.AddEntry(new AuditLogEntryInput
            {
                EntityType = AuditActionConstants.EntityTypes.Contract,
                EntityId = contract.Id,
                EntityCode = contract.ContractCode,
                Action = auditAction,
                ActorId = actorId,
                ActorName = actorName,
                ActorRole = actorRole,
                PreviousStatus = previousStatus,
                NewStatus = targetStatus,
                OldValues = new
                {
                    contract.ContractCode,
                    Status = previousStatus,
                    contract.EffectiveFrom,
                    contract.EffectiveTo
                },
                NewValues = new
                {
                    contract.ContractCode,
                    Status = targetStatus,
                    contract.EffectiveFrom,
                    contract.EffectiveTo,
                    EvaluatedDate = todayVn,
                    IsManualTrigger = isManualTrigger
                },
                Note = auditNote
            });

            if (existingKeys.Add(idempotencyKey))
            {
                outboxService.Enqueue(new OutboxEventInput
                {
                    EventType = outboxEventType,
                    AggregateType = OutboxAggregateTypes.Contract,
                    AggregateId = contract.Id,
                    IdempotencyKey = idempotencyKey,
                    Payload = new ContractLifecycleOutboxPayload
                    {
                        ContractId = contract.Id,
                        ContractCode = contract.ContractCode,
                        ContractName = contract.ContractName,
                        RecipientUserId = recipientUserId,
                        CreatedBy = contract.CreatedBy,
                        EffectiveFrom = contract.EffectiveFrom,
                        EffectiveTo = contract.EffectiveTo,
                        EvaluatedDate = todayVn,
                        PreviousStatus = previousStatus,
                        NewStatus = targetStatus
                    }
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task ProcessPriceListLifecycleAsync(
        DateOnly todayVn,
        DateTime nowUtc,
        bool isManualTrigger,
        Guid? actorId,
        string actorName,
        string actorRole,
        List<string> activatedCodes,
        List<string> supersededCodes,
        List<string> expiredCodes,
        CancellationToken cancellationToken)
    {
        // Bước 2a: Chuyển hết hiệu lực các bảng giá Approved/Effective đã quá ValidTo trước để giải phóng ràng buộc btree_gist
        var expiringCandidates = await dbContext.PriceLists
            .Where(p =>
                (p.Status == PriceListStatusConstants.Approved || p.Status == PriceListStatusConstants.Effective) &&
                p.ValidTo < todayVn)
            .OrderBy(p => p.ValidTo)
            .ThenBy(p => p.PriceListCode)
            .ToListAsync(cancellationToken);

        if (expiringCandidates.Count > 0)
        {
            var expIds = expiringCandidates.Select(x => x.Id).ToList();
            var expSubmitters = await ResolveLatestSubmittersAsync(DocumentTypeCodes.PriceList, expIds, cancellationToken);
            var expEmpMap = await ResolveEmployeeCodeMapAsync(expiringCandidates.Select(x => x.CreatedBy), cancellationToken);
            var expKeys = expiringCandidates
                .Select(p => $"pl-expire:{p.Id:N}:{todayVn:yyyyMMdd}")
                .Distinct(StringComparer.Ordinal)
                .ToList();
            var existingExpKeys = await LoadExistingOutboxKeysAsync(expKeys, cancellationToken);

            foreach (var pl in expiringCandidates)
            {
                var previousStatus = pl.Status;
                pl.Status = PriceListStatusConstants.Expired;
                pl.UpdatedBy = actorName;
                pl.UpdatedAt = nowUtc;
                pl.RowVersion += 1;

                var recipientUserId = ResolveRecipientUserId(pl.Id, pl.CreatedBy, expSubmitters, expEmpMap);

                auditLogService.AddEntry(new AuditLogEntryInput
                {
                    EntityType = AuditActionConstants.EntityTypes.PriceList,
                    EntityId = pl.Id,
                    EntityCode = pl.PriceListCode,
                    Action = AuditActionConstants.Actions.AutoExpire,
                    ActorId = actorId,
                    ActorName = actorName,
                    ActorRole = actorRole,
                    PreviousStatus = previousStatus,
                    NewStatus = PriceListStatusConstants.Expired,
                    OldValues = new { pl.PriceListCode, Status = previousStatus, pl.ValidFrom, pl.ValidTo, pl.VersionNumber },
                    NewValues = new { pl.PriceListCode, Status = PriceListStatusConstants.Expired, pl.ValidFrom, pl.ValidTo, EvaluatedDate = todayVn, IsManualTrigger = isManualTrigger },
                    Note = isManualTrigger
                        ? $"Cập nhật hết hiệu lực bảng giá {pl.PriceListCode} (quá ngày {pl.ValidTo:dd/MM/yyyy}, đánh giá ngày {todayVn:dd/MM/yyyy}) theo yêu cầu quản trị viên."
                        : $"Tự động chuyển bảng giá {pl.PriceListCode} sang Hết hiệu lực do đã quá ngày {pl.ValidTo:dd/MM/yyyy}."
                });

                var idempotencyKey = $"pl-expire:{pl.Id:N}:{todayVn:yyyyMMdd}";
                if (existingExpKeys.Add(idempotencyKey))
                {
                    outboxService.Enqueue(new OutboxEventInput
                    {
                        EventType = OutboxEventTypes.PriceListExpired,
                        AggregateType = OutboxAggregateTypes.PriceList,
                        AggregateId = pl.Id,
                        IdempotencyKey = idempotencyKey,
                        Payload = new PriceListLifecycleOutboxPayload
                        {
                            PriceListId = pl.Id,
                            PriceListCode = pl.PriceListCode,
                            PriceListName = pl.Name,
                            RecipientUserId = recipientUserId,
                            CreatedBy = pl.CreatedBy,
                            ValidFrom = pl.ValidFrom,
                            ValidTo = pl.ValidTo,
                            EvaluatedDate = todayVn,
                            PreviousStatus = previousStatus,
                            NewStatus = PriceListStatusConstants.Expired
                        }
                    });
                }

                expiredCodes.Add(pl.PriceListCode);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Bước 2b: Kích hoạt các bảng giá Approved đã đến ngày hiệu lực (ValidFrom <= todayVn <= ValidTo)
        var activatingCandidates = await dbContext.PriceLists
            .Where(p =>
                p.Status == PriceListStatusConstants.Approved &&
                p.ValidFrom <= todayVn &&
                p.ValidTo >= todayVn)
            .OrderBy(p => p.ValidFrom)
            .ThenBy(p => p.VersionNumber)
            .ThenBy(p => p.PriceListCode)
            .ToListAsync(cancellationToken);

        if (activatingCandidates.Count == 0)
        {
            return;
        }

        var actIds = activatingCandidates.Select(x => x.Id).ToList();
        var actSubmitters = await ResolveLatestSubmittersAsync(DocumentTypeCodes.PriceList, actIds, cancellationToken);
        var actEmpMap = await ResolveEmployeeCodeMapAsync(activatingCandidates.Select(x => x.CreatedBy), cancellationToken);
        var actKeys = activatingCandidates
            .Select(p => $"pl-activate:{p.Id:N}:{todayVn:yyyyMMdd}")
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var existingActKeys = await LoadExistingOutboxKeysAsync(actKeys, cancellationToken);

        foreach (var pl in activatingCandidates)
        {
            await PriceListOverlapHelper.AcquireScopeLockAsync(
                dbContext,
                pl.CustomerId,
                pl.ContractId,
                pl.ServiceCategory,
                cancellationToken);

            try
            {
                await PriceListOverlapHelper.EnsureNoIndependentOverlapAsync(
                    dbContext,
                    pl.CustomerId,
                    pl.ContractId,
                    pl.ServiceCategory,
                    pl.ValidFrom,
                    pl.ValidTo,
                    pl.RootPriceListId,
                    pl.Id,
                    includeApproved: false,
                    cancellationToken);
            }
            catch (DomainException ex) when (ex.ErrorCode == "PRICE_LIST_OVERLAP_CONFLICT")
            {
                logger.LogWarning(
                    "Skipped activating price list {PriceListCode} ({PriceListId}) due to overlap conflict: {Message}",
                    pl.PriceListCode,
                    pl.Id,
                    ex.Message);
                continue;
            }

            // Hạ bản cũ cùng chuỗi bằng ExecuteUpdateAsync + cắt valid_to trước khi bật bản mới Effective (PRC-04)
            var supersededInChain = await PriceListOverlapHelper.SupersedeSameChainPredecessorsAsync(
                dbContext,
                auditLogService,
                pl,
                nowUtc,
                actorId,
                actorName,
                actorRole,
                cancellationToken);

            supersededCodes.AddRange(supersededInChain);

            var previousStatus = pl.Status;
            pl.Status = PriceListStatusConstants.Effective;
            pl.EffectiveAt = nowUtc;
            pl.UpdatedBy = actorName;
            pl.UpdatedAt = nowUtc;
            pl.RowVersion += 1;

            var recipientUserId = ResolveRecipientUserId(pl.Id, pl.CreatedBy, actSubmitters, actEmpMap);

            auditLogService.AddEntry(new AuditLogEntryInput
            {
                EntityType = AuditActionConstants.EntityTypes.PriceList,
                EntityId = pl.Id,
                EntityCode = pl.PriceListCode,
                Action = AuditActionConstants.Actions.AutoActivate,
                ActorId = actorId,
                ActorName = actorName,
                ActorRole = actorRole,
                PreviousStatus = previousStatus,
                NewStatus = PriceListStatusConstants.Effective,
                OldValues = new { pl.PriceListCode, Status = previousStatus, pl.ValidFrom, pl.ValidTo, pl.VersionNumber },
                NewValues = new { pl.PriceListCode, Status = PriceListStatusConstants.Effective, pl.ValidFrom, pl.ValidTo, pl.EffectiveAt, EvaluatedDate = todayVn, IsManualTrigger = isManualTrigger },
                Note = isManualTrigger
                    ? $"Kích hoạt hiệu lực bảng giá {pl.PriceListCode} (hiệu lực từ {pl.ValidFrom:dd/MM/yyyy}, đánh giá ngày {todayVn:dd/MM/yyyy}) theo yêu cầu quản trị viên."
                    : $"Tự động kích hoạt bảng giá {pl.PriceListCode} sang Đang hiệu lực từ ngày {pl.ValidFrom:dd/MM/yyyy}."
            });

            var idempotencyKey = $"pl-activate:{pl.Id:N}:{todayVn:yyyyMMdd}";
            if (existingActKeys.Add(idempotencyKey))
            {
                outboxService.Enqueue(new OutboxEventInput
                {
                    EventType = OutboxEventTypes.PriceListActivated,
                    AggregateType = OutboxAggregateTypes.PriceList,
                    AggregateId = pl.Id,
                    IdempotencyKey = idempotencyKey,
                    Payload = new PriceListLifecycleOutboxPayload
                    {
                        PriceListId = pl.Id,
                        PriceListCode = pl.PriceListCode,
                        PriceListName = pl.Name,
                        RecipientUserId = recipientUserId,
                        CreatedBy = pl.CreatedBy,
                        ValidFrom = pl.ValidFrom,
                        ValidTo = pl.ValidTo,
                        EvaluatedDate = todayVn,
                        PreviousStatus = previousStatus,
                        NewStatus = PriceListStatusConstants.Effective
                    }
                });
            }

            activatedCodes.Add(pl.PriceListCode);

            // Lưu ngay từng bảng giá vừa kích hoạt trong transaction để các vòng lặp sau nhìn thấy trạng thái Effective mới nhất
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<(int ContractAlerts, int PriceListAlerts)> ScanExpiryAlertsAsync(
        DateOnly todayVn,
        CancellationToken cancellationToken)
    {
        var thresholdsAsc = ResolveNormalizedThresholds();
        var maxThreshold = thresholdsAsc[^1];
        var maxExpiryDate = todayVn.AddDays(maxThreshold);

        var expiringContracts = await dbContext.Contracts
            .AsNoTracking()
            .Where(c =>
                c.Status == ContractStatusConstants.Active &&
                c.EffectiveTo >= todayVn &&
                c.EffectiveTo <= maxExpiryDate)
            .OrderBy(c => c.EffectiveTo)
            .ThenBy(c => c.ContractCode)
            .Select(c => new
            {
                c.Id,
                c.ContractCode,
                c.ContractName,
                c.EffectiveTo,
                c.CreatedBy
            })
            .ToListAsync(cancellationToken);

        var expiringPriceLists = await dbContext.PriceLists
            .AsNoTracking()
            .Where(p =>
                p.Status == PriceListStatusConstants.Effective &&
                p.ValidTo >= todayVn &&
                p.ValidTo <= maxExpiryDate)
            .OrderBy(p => p.ValidTo)
            .ThenBy(p => p.PriceListCode)
            .Select(p => new
            {
                p.Id,
                p.PriceListCode,
                p.Name,
                p.ValidTo,
                p.CreatedBy
            })
            .ToListAsync(cancellationToken);

        var candidates = new List<ExpiryAlertCandidate>(expiringContracts.Count + expiringPriceLists.Count);

        foreach (var c in expiringContracts)
        {
            var daysRemaining = c.EffectiveTo.DayNumber - todayVn.DayNumber;
            var bucket = ResolveExpiryBucket(daysRemaining, thresholdsAsc);
            if (!bucket.HasValue)
            {
                continue;
            }

            candidates.Add(new ExpiryAlertCandidate(
                DocumentTypeCodes.Contract,
                OutboxEventTypes.ContractExpiringSoon,
                OutboxAggregateTypes.Contract,
                c.Id,
                c.ContractCode,
                c.ContractName,
                c.EffectiveTo,
                daysRemaining,
                bucket.Value.ThresholdDays,
                bucket.Value.Severity,
                c.CreatedBy,
                BuildExpiryAlertIdempotencyKey(DocumentTypeCodes.Contract, c.Id, c.EffectiveTo, bucket.Value.ThresholdDays)));
        }

        foreach (var p in expiringPriceLists)
        {
            var daysRemaining = p.ValidTo.DayNumber - todayVn.DayNumber;
            var bucket = ResolveExpiryBucket(daysRemaining, thresholdsAsc);
            if (!bucket.HasValue)
            {
                continue;
            }

            candidates.Add(new ExpiryAlertCandidate(
                DocumentTypeCodes.PriceList,
                OutboxEventTypes.PriceListExpiringSoon,
                OutboxAggregateTypes.PriceList,
                p.Id,
                p.PriceListCode,
                p.Name,
                p.ValidTo,
                daysRemaining,
                bucket.Value.ThresholdDays,
                bucket.Value.Severity,
                p.CreatedBy,
                BuildExpiryAlertIdempotencyKey(DocumentTypeCodes.PriceList, p.Id, p.ValidTo, bucket.Value.ThresholdDays)));
        }

        if (candidates.Count == 0)
        {
            return (0, 0);
        }

        // Lọc batch 1 lần toàn bộ khóa đã tồn tại trong outbox_events để tuyệt đối không sinh lỗi 23505 khi chạy lặp
        var candidateKeys = candidates.Select(x => x.IdempotencyKey).Distinct(StringComparer.Ordinal).ToList();
        var existingKeys = await LoadExistingOutboxKeysAsync(candidateKeys, cancellationToken);

        var pendingCandidates = candidates
            .Where(c => !existingKeys.Contains(c.IdempotencyKey))
            .ToList();

        if (pendingCandidates.Count == 0)
        {
            return (0, 0);
        }

        var contractIds = pendingCandidates
            .Where(x => x.DocumentTypeCode == DocumentTypeCodes.Contract)
            .Select(x => x.DocumentId)
            .Distinct()
            .ToList();

        var priceListIds = pendingCandidates
            .Where(x => x.DocumentTypeCode == DocumentTypeCodes.PriceList)
            .Select(x => x.DocumentId)
            .Distinct()
            .ToList();

        var contractSubmitters = contractIds.Count > 0
            ? await ResolveLatestSubmittersAsync(DocumentTypeCodes.Contract, contractIds, cancellationToken)
            : new Dictionary<Guid, Guid>();

        var priceListSubmitters = priceListIds.Count > 0
            ? await ResolveLatestSubmittersAsync(DocumentTypeCodes.PriceList, priceListIds, cancellationToken)
            : new Dictionary<Guid, Guid>();

        var employeeCodeMap = await ResolveEmployeeCodeMapAsync(
            pendingCandidates.Select(x => x.CreatedBy),
            cancellationToken);

        var contractAlertCount = 0;
        var priceListAlertCount = 0;

        foreach (var item in pendingCandidates)
        {
            if (!existingKeys.Add(item.IdempotencyKey))
            {
                continue;
            }

            var submitters = item.DocumentTypeCode == DocumentTypeCodes.Contract
                ? contractSubmitters
                : priceListSubmitters;

            var primaryRecipientId = ResolveRecipientUserId(
                item.DocumentId,
                item.CreatedBy,
                submitters,
                employeeCodeMap);

            outboxService.Enqueue(new OutboxEventInput
            {
                EventType = item.OutboxEventType,
                AggregateType = item.AggregateType,
                AggregateId = item.DocumentId,
                IdempotencyKey = item.IdempotencyKey,
                Payload = new DocumentExpiringSoonOutboxPayload
                {
                    DocumentTypeCode = item.DocumentTypeCode,
                    DocumentId = item.DocumentId,
                    DocumentCode = item.DocumentCode,
                    DocumentTitle = item.DocumentTitle,
                    ExpiryDate = item.ExpiryDate,
                    EvaluatedDate = todayVn,
                    DaysRemaining = item.DaysRemaining,
                    ThresholdDays = item.ThresholdDays,
                    Severity = item.Severity,
                    PrimaryRecipientUserId = primaryRecipientId,
                    CreatedBy = item.CreatedBy
                }
            });

            if (item.DocumentTypeCode == DocumentTypeCodes.Contract)
            {
                contractAlertCount++;
            }
            else
            {
                priceListAlertCount++;
            }
        }

        return (contractAlertCount, priceListAlertCount);
    }

    private int[] ResolveNormalizedThresholds()
    {
        var configured = expiryAlertsOptions.Value.ThresholdDays;
        if (configured is null || configured.Length == 0)
        {
            return DefaultThresholdsAsc;
        }

        var normalized = configured
            .Where(x => x > 0)
            .Distinct()
            .OrderBy(x => x)
            .ToArray();

        return normalized.Length > 0 ? normalized : DefaultThresholdsAsc;
    }

    private async Task<HashSet<string>> LoadExistingOutboxKeysAsync(
        IReadOnlyCollection<string> candidateKeys,
        CancellationToken cancellationToken)
    {
        if (candidateKeys.Count == 0)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        var existing = await dbContext.OutboxEvents
            .AsNoTracking()
            .Where(o => candidateKeys.Contains(o.IdempotencyKey))
            .Select(o => o.IdempotencyKey)
            .ToListAsync(cancellationToken);

        return existing.ToHashSet(StringComparer.Ordinal);
    }

    private async Task<bool> TryAcquireAdvisoryLockAsync(CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.Transaction = dbContext.Database.CurrentTransaction?.GetDbTransaction();
            command.CommandText = "SELECT pg_try_advisory_xact_lock(@lockKey);";

            var param = command.CreateParameter();
            param.ParameterName = "@lockKey";
            param.Value = LifecycleAdvisoryLockKey;
            command.Parameters.Add(param);

            var result = await command.ExecuteScalarAsync(cancellationToken);
            return result is bool acquired && acquired;
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    private async Task<Dictionary<Guid, Guid>> ResolveLatestSubmittersAsync(
        string documentTypeCode,
        IReadOnlyCollection<Guid> documentIds,
        CancellationToken cancellationToken)
    {
        var instances = await dbContext.WorkflowInstances
            .AsNoTracking()
            .Where(w =>
                w.DocumentTypeCode == documentTypeCode &&
                documentIds.Contains(w.DocumentId))
            .OrderByDescending(w => w.Status == WorkflowInstanceStatuses.Approved)
            .ThenByDescending(w => w.SubmittedAt)
            .Select(w => new { w.DocumentId, w.SubmittedByUserId })
            .ToListAsync(cancellationToken);

        var result = new Dictionary<Guid, Guid>();
        foreach (var item in instances)
        {
            result.TryAdd(item.DocumentId, item.SubmittedByUserId);
        }

        return result;
    }

    private async Task<Dictionary<string, Guid>> ResolveEmployeeCodeMapAsync(
        IEnumerable<string> createdByValues,
        CancellationToken cancellationToken)
    {
        var codes = createdByValues
            .Select(ContractLifecycleService.ExtractEmployeeCode)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c!.ToUpperInvariant())
            .Distinct()
            .ToList();

        if (codes.Count == 0)
        {
            return new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        }

        var users = await dbContext.Users
            .AsNoTracking()
            .Where(u => codes.Contains(u.EmployeeCode.ToUpper()))
            .Select(u => new { u.EmployeeCode, u.Id })
            .ToListAsync(cancellationToken);

        var map = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in users)
        {
            map.TryAdd(u.EmployeeCode, u.Id);
        }

        return map;
    }

    private static Guid? ResolveRecipientUserId(
        Guid documentId,
        string createdBy,
        IReadOnlyDictionary<Guid, Guid> submittersByDoc,
        IReadOnlyDictionary<string, Guid> employeeCodeMap)
    {
        if (submittersByDoc.TryGetValue(documentId, out var submitterId))
        {
            return submitterId;
        }

        var employeeCode = ContractLifecycleService.ExtractEmployeeCode(createdBy);
        if (!string.IsNullOrWhiteSpace(employeeCode) &&
            employeeCodeMap.TryGetValue(employeeCode, out var creatorId))
        {
            return creatorId;
        }

        return null;
    }

    private sealed record ExpiryAlertCandidate(
        string DocumentTypeCode,
        string OutboxEventType,
        string AggregateType,
        Guid DocumentId,
        string DocumentCode,
        string DocumentTitle,
        DateOnly ExpiryDate,
        int DaysRemaining,
        int ThresholdDays,
        string Severity,
        string CreatedBy,
        string IdempotencyKey);
}
