using System.Data;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class ContractLifecycleService(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    IOutboxService outboxService,
    ILogger<ContractLifecycleService> logger) : IContractLifecycleService
{
    private const long LifecycleAdvisoryLockKey = 740202604L;

    public async Task<ContractLifecycleRunResult> RunAsync(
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

                logger.LogInformation("Skipped contract lifecycle job because another worker holds the advisory lock.");
                return new ContractLifecycleRunResult
                {
                    EvaluatedDate = todayVn,
                    LockAcquired = false,
                    ActivatedCount = 0,
                    ExpiredCount = 0,
                    ActivatedContractCodes = [],
                    ExpiredContractCodes = [],
                    ExecutedAtUtc = nowUtc
                };
            }
        }

        // Truyền tác nhân tường minh để không bị CurrentUserService fallback về NV-KD-001 khi chạy nền
        Guid? actorId = isManualTrigger && currentUserService.IsAuthenticated
            ? currentUserService.UserId
            : null;
        var actorName = isManualTrigger && currentUserService.IsAuthenticated
            ? currentUserService.ActorDisplay
            : AuditActionConstants.SystemActors.BackgroundJobName;
        var actorRole = isManualTrigger && currentUserService.IsAuthenticated
            ? (currentUserService.Role ?? RoleConstants.Admin)
            : AuditActionConstants.SystemActors.BackgroundJobRole;

        var candidates = await dbContext.Contracts
            .Where(c =>
                (c.Status == ContractStatusConstants.Approved && (c.EffectiveFrom <= todayVn || c.EffectiveTo < todayVn)) ||
                (c.Status == ContractStatusConstants.Active && c.EffectiveTo < todayVn))
            .OrderBy(c => c.ContractCode)
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return new ContractLifecycleRunResult
            {
                EvaluatedDate = todayVn,
                LockAcquired = true,
                ActivatedCount = 0,
                ExpiredCount = 0,
                ActivatedContractCodes = [],
                ExpiredContractCodes = [],
                ExecutedAtUtc = nowUtc
            };
        }

        var candidateIds = candidates.Select(x => x.Id).ToList();
        var latestSubmitterByContract = await ResolveLatestSubmittersAsync(candidateIds, cancellationToken);
        var employeeCodeMap = await ResolveEmployeeCodeMapAsync(candidates.Select(x => x.CreatedBy), cancellationToken);

        var activatedCodes = new List<string>();
        var expiredCodes = new List<string>();

        foreach (var contract in candidates)
        {
            var previousStatus = contract.Status;
            string targetStatus;
            string auditAction;
            string outboxEventType;
            string idempotencyPrefix;
            string auditNote;

            if (contract.EffectiveTo < todayVn)
            {
                targetStatus = ContractStatusConstants.Expired;
                auditAction = AuditActionConstants.Actions.AutoExpire;
                outboxEventType = OutboxEventTypes.ContractExpired;
                idempotencyPrefix = "ctr-expire";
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
                idempotencyPrefix = "ctr-activate";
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
                latestSubmitterByContract,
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

            outboxService.Enqueue(new OutboxEventInput
            {
                EventType = outboxEventType,
                AggregateType = OutboxAggregateTypes.Contract,
                AggregateId = contract.Id,
                IdempotencyKey = $"{idempotencyPrefix}:{contract.Id:N}:{todayVn:yyyyMMdd}",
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

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        logger.LogInformation(
            "Contract lifecycle job completed for {Date}: activated={Activated}, expired={Expired}, manual={Manual}",
            todayVn,
            activatedCodes.Count,
            expiredCodes.Count,
            isManualTrigger);

        return new ContractLifecycleRunResult
        {
            EvaluatedDate = todayVn,
            LockAcquired = true,
            ActivatedCount = activatedCodes.Count,
            ExpiredCount = expiredCodes.Count,
            ActivatedContractCodes = activatedCodes,
            ExpiredContractCodes = expiredCodes,
            ExecutedAtUtc = nowUtc
        };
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
        IReadOnlyCollection<Guid> contractIds,
        CancellationToken cancellationToken)
    {
        var instances = await dbContext.WorkflowInstances
            .AsNoTracking()
            .Where(w =>
                w.DocumentTypeCode == DocumentTypeCodes.Contract &&
                contractIds.Contains(w.DocumentId))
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
            .Select(ExtractEmployeeCode)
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
        Guid contractId,
        string createdBy,
        IReadOnlyDictionary<Guid, Guid> submittersByContract,
        IReadOnlyDictionary<string, Guid> employeeCodeMap)
    {
        if (submittersByContract.TryGetValue(contractId, out var submitterId))
        {
            return submitterId;
        }

        var employeeCode = ExtractEmployeeCode(createdBy);
        if (!string.IsNullOrWhiteSpace(employeeCode) &&
            employeeCodeMap.TryGetValue(employeeCode, out var creatorId))
        {
            return creatorId;
        }

        return null;
    }

    public static string? ExtractEmployeeCode(string? actorDisplay)
    {
        if (string.IsNullOrWhiteSpace(actorDisplay))
        {
            return null;
        }

        var separatorIndex = actorDisplay.IndexOf('|');
        if (separatorIndex <= 0)
        {
            return null;
        }

        var code = actorDisplay[..separatorIndex].Trim();
        return string.IsNullOrWhiteSpace(code) ? null : code;
    }
}
