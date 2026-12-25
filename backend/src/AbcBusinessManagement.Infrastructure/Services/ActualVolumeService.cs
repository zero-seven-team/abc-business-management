using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AbcBusinessManagement.Application.ActualVolumes;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.ActualVolumes;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class ActualVolumeService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    IOutboxService outboxService,
    IDocumentCodeGenerator documentCodeGenerator,
    IDateTimeProvider dateTimeProvider) : IActualVolumeService
{
    private const int MinReopenReasonLength = 5;
    private const int MinUnlockReasonLength = 10;

    public async Task<PagedResult<ActualVolumeSummaryResponse>> GetActualVolumesAsync(
        ActualVolumeQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => query.PageSize
        };

        var dbQuery = dbContext.ActualVolumeRecords
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Contract)
            .Include(x => x.Items)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            dbQuery = dbQuery.Where(x =>
                EF.Functions.ILike(x.VolumeCode, pattern) ||
                EF.Functions.ILike(x.Contract.ContractCode, pattern) ||
                EF.Functions.ILike(x.Contract.ContractName, pattern) ||
                EF.Functions.ILike(x.Customer.CompanyName, pattern) ||
                EF.Functions.ILike(x.Customer.CustomerCode, pattern));
        }

        if (query.CustomerId.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.CustomerId == query.CustomerId.Value);
        }

        if (query.ContractId.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.ContractId == query.ContractId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.BillingPeriod))
        {
            var period = query.BillingPeriod.Trim();
            dbQuery = dbQuery.Where(x => x.BillingPeriod == period);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            dbQuery = dbQuery.Where(x => x.Status == status);
        }

        var totalItems = await dbQuery.CountAsync(cancellationToken);

        var rows = await dbQuery
            .OrderByDescending(x => x.BillingPeriod)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows.Select(x => new ActualVolumeSummaryResponse
        {
            Id = x.Id,
            VolumeCode = x.VolumeCode,
            CustomerId = x.CustomerId,
            CustomerCode = x.Customer.CustomerCode,
            CustomerName = x.Customer.CompanyName,
            ContractId = x.ContractId,
            ContractCode = x.Contract.ContractCode,
            ContractName = x.Contract.ContractName,
            BillingPeriod = x.BillingPeriod,
            PeriodFrom = x.PeriodFrom,
            PeriodTo = x.PeriodTo,
            Status = x.Status,
            IsBilled = x.IsBilled,
            ItemCount = x.Items.Count,
            TotalQuantitySummary = FormatQuantitySummary(x.Items),
            UnlockCount = x.UnlockCount,
            CreatedBy = x.CreatedBy,
            CreatedAt = x.CreatedAt
        }).ToList();

        return new PagedResult<ActualVolumeSummaryResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public async Task<ActualVolumeDetailResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.ActualVolumeRecords
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Contract)
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            throw new DomainException(
                "ACTUAL_VOLUME_NOT_FOUND",
                $"Không tìm thấy bản ghi sản lượng thực tế với mã định danh '{id}'.");
        }

        var role = currentUserService.Role ?? string.Empty;
        var isOpsOrAdmin = IsRole(role, RoleConstants.Operations, RoleConstants.Admin);
        var isReconciler = IsRole(role, RoleConstants.Operations, RoleConstants.Accounting, RoleConstants.Admin);
        var isLocker = IsRole(role, RoleConstants.Operations, RoleConstants.Management, RoleConstants.Admin);
        var isUnlocker = IsRole(role, RoleConstants.Management, RoleConstants.Admin);
        var contractNotCancelled = !string.Equals(entity.Contract.Status, ContractStatusConstants.Cancelled, StringComparison.OrdinalIgnoreCase);

        return new ActualVolumeDetailResponse
        {
            Id = entity.Id,
            VolumeCode = entity.VolumeCode,
            CustomerId = entity.CustomerId,
            CustomerCode = entity.Customer.CustomerCode,
            CustomerName = entity.Customer.CompanyName,
            ContractId = entity.ContractId,
            ContractCode = entity.Contract.ContractCode,
            ContractName = entity.Contract.ContractName,
            ContractStatus = entity.Contract.Status,
            BillingPeriod = entity.BillingPeriod,
            PeriodFrom = entity.PeriodFrom,
            PeriodTo = entity.PeriodTo,
            Status = entity.Status,
            IsBilled = entity.IsBilled,
            Notes = entity.Notes,
            ReconciledBy = entity.ReconciledBy,
            ReconciledAt = entity.ReconciledAt,
            LockedBy = entity.LockedBy,
            LockedAt = entity.LockedAt,
            UnlockedBy = entity.UnlockedBy,
            UnlockedAt = entity.UnlockedAt,
            UnlockReason = entity.UnlockReason,
            UnlockCount = entity.UnlockCount,
            CreatedBy = entity.CreatedBy,
            UpdatedBy = entity.UpdatedBy,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            RowVersion = entity.RowVersion,
            CanEdit = isOpsOrAdmin && entity.Status == ActualVolumeStatusConstants.Draft,
            CanDelete = isOpsOrAdmin && entity.Status == ActualVolumeStatusConstants.Draft,
            CanReconcile = isReconciler && entity.Status == ActualVolumeStatusConstants.Draft && contractNotCancelled && entity.Items.Count > 0,
            CanReopenDraft = isReconciler && entity.Status == ActualVolumeStatusConstants.Reconciled,
            CanLock = isLocker && entity.Status == ActualVolumeStatusConstants.Reconciled && contractNotCancelled && entity.Items.Count > 0,
            CanUnlock = isUnlocker && entity.Status == ActualVolumeStatusConstants.Locked && !entity.IsBilled,
            Items = entity.Items
                .OrderBy(i => i.SortOrder)
                .ThenBy(i => i.ServiceCode)
                .Select(i => new ActualVolumeItemResponse
                {
                    Id = i.Id,
                    ServiceCode = i.ServiceCode,
                    ServiceName = i.ServiceName,
                    ServiceCategory = i.ServiceCategory,
                    ServiceCategoryName = ServiceCategories.GetDisplayName(i.ServiceCategory),
                    UnitOfMeasure = i.UnitOfMeasure,
                    UnitDisplayName = UnitOfMeasures.GetDisplayName(i.UnitOfMeasure),
                    Quantity = i.Quantity,
                    OperationDate = i.OperationDate,
                    ReferenceNo = i.ReferenceNo,
                    Notes = i.Notes,
                    PriceListItemId = i.PriceListItemId,
                    SortOrder = i.SortOrder
                })
                .ToList()
        };
    }

    public async Task<ActualVolumeDetailResponse> CreateAsync(
        CreateActualVolumeRequest request,
        CancellationToken cancellationToken = default)
    {
        ActualVolumeValidator.ValidateCreate(
            request,
            out var normalizedPeriod,
            out var monthStart,
            out var monthEnd,
            out var trimmedNotes,
            out var normalizedItems);

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        await AcquireContractPeriodLockAsync(request.ContractId, normalizedPeriod, cancellationToken);

        var contract = await dbContext.Contracts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.ContractId, cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{request.ContractId}'.");
        }

        if (!string.Equals(contract.Status, ContractStatusConstants.Active, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CONTRACT_NOT_ACTIVE_FOR_VOLUME",
                $"Hợp đồng '{contract.ContractCode}' hiện ở trạng thái '{contract.Status}', chỉ được ghi nhận sản lượng mới cho hợp đồng Đang hiệu lực (Active).");
        }

        EnsurePeriodWithinContractAndMonthIntersection(
            request.PeriodFrom,
            request.PeriodTo,
            monthStart,
            monthEnd,
            contract);

        var exists = await dbContext.ActualVolumeRecords
            .AsNoTracking()
            .AnyAsync(
                x => x.ContractId == request.ContractId && x.BillingPeriod == normalizedPeriod,
                cancellationToken);

        if (exists)
        {
            throw new DomainException(
                "ACTUAL_VOLUME_PERIOD_EXISTS",
                $"Hợp đồng '{contract.ContractCode}' đã có bản ghi sản lượng cho kỳ '{normalizedPeriod}'.");
        }

        await ValidatePriceListItemReferencesAsync(normalizedItems, cancellationToken);

        var code = await documentCodeGenerator.GenerateNextCodeAsync(
            ActualVolumeStatusConstants.DocumentSequenceTypeCode,
            ActualVolumeStatusConstants.CodePrefix,
            cancellationToken);

        var newId = Guid.NewGuid();
        var nowUtc = dateTimeProvider.UtcNow;

        var entity = new ActualVolumeRecord
        {
            Id = newId,
            VolumeCode = code,
            CustomerId = contract.CustomerId,
            ContractId = contract.Id,
            BillingPeriod = normalizedPeriod,
            PeriodFrom = request.PeriodFrom,
            PeriodTo = request.PeriodTo,
            Status = ActualVolumeStatusConstants.Draft,
            IsBilled = false,
            Notes = trimmedNotes,
            UnlockCount = 0,
            CreatedBy = currentUserService.ActorDisplay,
            CreatedAt = nowUtc,
            RowVersion = 1,
            Items = normalizedItems.Select(i => new ActualVolumeItem
            {
                Id = Guid.NewGuid(),
                ActualVolumeRecordId = newId,
                ServiceCode = i.ServiceCode,
                ServiceName = i.ServiceName,
                ServiceCategory = i.ServiceCategory,
                UnitOfMeasure = i.UnitOfMeasure,
                Quantity = i.Quantity,
                OperationDate = i.OperationDate,
                ReferenceNo = i.ReferenceNo,
                Notes = i.Notes,
                PriceListItemId = i.PriceListItemId,
                SortOrder = i.SortOrder,
                CreatedAt = nowUtc
            }).ToList()
        };

        dbContext.ActualVolumeRecords.Add(entity);

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.ActualVolume,
            EntityId = entity.Id,
            EntityCode = entity.VolumeCode,
            Action = AuditActionConstants.Actions.Create,
            PreviousStatus = null,
            NewStatus = entity.Status,
            NewValues = BuildAuditSnapshot(entity),
            Note = $"Ghi nhận sản lượng thực tế kỳ {entity.BillingPeriod} cho hợp đồng '{contract.ContractCode}'."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException(
                "ACTUAL_VOLUME_PERIOD_EXISTS",
                $"Hợp đồng '{contract.ContractCode}' đã có bản ghi sản lượng cho kỳ '{normalizedPeriod}'.");
        }

        return await GetByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<ActualVolumeDetailResponse> UpdateAsync(
        Guid id,
        UpdateActualVolumeRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var entity = await LockAndLoadRecordAsync(id, includeItems: true, cancellationToken);

        if (entity.Status == ActualVolumeStatusConstants.Locked)
        {
            throw new DomainException(
                "VOLUME_PERIOD_LOCKED",
                $"Kỳ sản lượng '{entity.VolumeCode}' đã khóa kỳ nên không thể chỉnh sửa trực tiếp.");
        }

        if (entity.Status != ActualVolumeStatusConstants.Draft)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                $"Chỉ cho phép chỉnh sửa sản lượng ở trạng thái Đang nhập liệu (hiện tại: {ActualVolumeStatusConstants.GetVietnameseLabel(entity.Status)}).");
        }

        if (request?.ExpectedRowVersion.HasValue == true && entity.RowVersion != request.ExpectedRowVersion.Value)
        {
            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Bản ghi sản lượng vừa bị cập nhật đồng thời. Vui lòng tải lại dữ liệu trước khi lưu.");
        }

        ActualVolumeValidator.ValidateUpdate(
            request,
            entity.BillingPeriod,
            out var monthStart,
            out var monthEnd,
            out var trimmedNotes,
            out var normalizedItems);

        EnsurePeriodWithinContractAndMonthIntersection(
            request!.PeriodFrom,
            request.PeriodTo,
            monthStart,
            monthEnd,
            entity.Contract);

        await ValidatePriceListItemReferencesAsync(normalizedItems, cancellationToken);

        var oldSnapshot = BuildAuditSnapshot(entity);
        var nowUtc = dateTimeProvider.UtcNow;

        // Tách các dòng cũ khỏi ChangeTracker trước khi xóa trực tiếp bằng ExecuteDeleteAsync
        // để tránh EF Core phát sinh câu lệnh DELETE lặp lại gây DbUpdateConcurrencyException
        foreach (var existingItem in entity.Items.ToList())
        {
            dbContext.Entry(existingItem).State = EntityState.Detached;
        }
        entity.Items.Clear();

        await dbContext.ActualVolumeItems
            .Where(x => x.ActualVolumeRecordId == entity.Id)
            .ExecuteDeleteAsync(cancellationToken);

        entity.PeriodFrom = request.PeriodFrom;
        entity.PeriodTo = request.PeriodTo;
        entity.Notes = trimmedNotes;
        entity.UpdatedBy = currentUserService.ActorDisplay;
        entity.UpdatedAt = nowUtc;
        entity.RowVersion += 1;

        var replacementItems = normalizedItems.Select(i => new ActualVolumeItem
        {
            Id = Guid.NewGuid(),
            ActualVolumeRecordId = entity.Id,
            ServiceCode = i.ServiceCode,
            ServiceName = i.ServiceName,
            ServiceCategory = i.ServiceCategory,
            UnitOfMeasure = i.UnitOfMeasure,
            Quantity = i.Quantity,
            OperationDate = i.OperationDate,
            ReferenceNo = i.ReferenceNo,
            Notes = i.Notes,
            PriceListItemId = i.PriceListItemId,
            SortOrder = i.SortOrder,
            CreatedAt = nowUtc
        }).ToList();

        dbContext.ActualVolumeItems.AddRange(replacementItems);

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.ActualVolume,
            EntityId = entity.Id,
            EntityCode = entity.VolumeCode,
            Action = AuditActionConstants.Actions.Update,
            PreviousStatus = entity.Status,
            NewStatus = entity.Status,
            OldValues = oldSnapshot,
            NewValues = BuildAuditSnapshot(entity, replacementItems),
            Note = $"Cập nhật số liệu sản lượng kỳ {entity.BillingPeriod}."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Bản ghi sản lượng vừa bị thay đổi đồng thời. Vui lòng tải lại và thử lại.");
        }

        return await GetByIdAsync(entity.Id, cancellationToken);
    }

    public async Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var entity = await LockAndLoadRecordAsync(id, includeItems: true, cancellationToken);

        if (entity.Status == ActualVolumeStatusConstants.Locked)
        {
            throw new DomainException(
                "VOLUME_PERIOD_LOCKED",
                $"Kỳ sản lượng '{entity.VolumeCode}' đã khóa kỳ nên không thể xóa.");
        }

        if (entity.Status != ActualVolumeStatusConstants.Draft)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                $"Chỉ cho phép xóa bản ghi sản lượng ở trạng thái Đang nhập liệu.");
        }

        var oldSnapshot = BuildAuditSnapshot(entity);
        dbContext.ActualVolumeRecords.Remove(entity);

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.ActualVolume,
            EntityId = entity.Id,
            EntityCode = entity.VolumeCode,
            Action = AuditActionConstants.Actions.Delete,
            PreviousStatus = entity.Status,
            NewStatus = "Deleted",
            OldValues = oldSnapshot,
            Note = $"Xóa bản ghi sản lượng nháp '{entity.VolumeCode}' kỳ {entity.BillingPeriod}."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
    }

    public async Task<ActualVolumeDetailResponse> ReconcileAsync(
        Guid id,
        ActualVolumeTransitionRequest? request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var entity = await LockAndLoadRecordAsync(id, includeItems: true, cancellationToken);

        if (entity.Status != ActualVolumeStatusConstants.Draft)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                $"Chỉ có thể xác nhận đối soát sản lượng từ trạng thái Đang nhập liệu (hiện tại: {ActualVolumeStatusConstants.GetVietnameseLabel(entity.Status)}).");
        }

        EnsureRowVersionMatches(entity, request?.ExpectedRowVersion);
        EnsureContractNotCancelled(entity.Contract);

        if (entity.Items.Count == 0 || entity.Items.Any(i => i.Quantity <= 0))
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                "Bản ghi sản lượng phải có ít nhất 1 dòng dịch vụ có số lượng lớn hơn 0 trước khi đối soát.");
        }

        var nowUtc = dateTimeProvider.UtcNow;
        var actorDisplay = currentUserService.ActorDisplay;
        var previousStatus = entity.Status;

        entity.Status = ActualVolumeStatusConstants.Reconciled;
        entity.ReconciledBy = actorDisplay;
        entity.ReconciledAt = nowUtc;
        entity.UpdatedBy = actorDisplay;
        entity.UpdatedAt = nowUtc;
        entity.RowVersion += 1;

        var note = string.IsNullOrWhiteSpace(request?.Note)
            ? $"Xác nhận đối soát sản lượng kỳ {entity.BillingPeriod}."
            : request.Note.Trim();

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.ActualVolume,
            EntityId = entity.Id,
            EntityCode = entity.VolumeCode,
            Action = AuditActionConstants.Actions.Reconcile,
            PreviousStatus = previousStatus,
            NewStatus = entity.Status,
            NewValues = new { status = entity.Status, reconciledBy = actorDisplay, reconciledAt = nowUtc, note },
            Note = note
        });

        await SaveWithConcurrencyGuardAsync(transaction, cancellationToken);
        return await GetByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<ActualVolumeDetailResponse> ReopenDraftAsync(
        Guid id,
        ReopenActualVolumeDraftRequest? request,
        CancellationToken cancellationToken = default)
    {
        var trimmedReason = request?.Reason?.Trim() ?? string.Empty;
        if (trimmedReason.Length < MinReopenReasonLength)
        {
            throw new DomainException(
                "COMMENT_REQUIRED",
                $"Vui lòng nhập lý do mở lại bản nháp tối thiểu {MinReopenReasonLength} ký tự.");
        }

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var entity = await LockAndLoadRecordAsync(id, includeItems: false, cancellationToken);

        if (entity.Status != ActualVolumeStatusConstants.Reconciled)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                "Chỉ có thể mở lại bản nháp khi sản lượng đang ở trạng thái Đã đối soát.");
        }

        EnsureRowVersionMatches(entity, request?.ExpectedRowVersion);

        var nowUtc = dateTimeProvider.UtcNow;
        var actorDisplay = currentUserService.ActorDisplay;
        var previousStatus = entity.Status;

        entity.Status = ActualVolumeStatusConstants.Draft;
        entity.ReconciledBy = null;
        entity.ReconciledAt = null;
        entity.UpdatedBy = actorDisplay;
        entity.UpdatedAt = nowUtc;
        entity.RowVersion += 1;

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.ActualVolume,
            EntityId = entity.Id,
            EntityCode = entity.VolumeCode,
            Action = AuditActionConstants.Actions.ReopenDraft,
            PreviousStatus = previousStatus,
            NewStatus = entity.Status,
            NewValues = new { status = entity.Status, reason = trimmedReason },
            Note = trimmedReason
        });

        await SaveWithConcurrencyGuardAsync(transaction, cancellationToken);
        return await GetByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<ActualVolumeDetailResponse> LockAsync(
        Guid id,
        ActualVolumeTransitionRequest? request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var entity = await LockAndLoadRecordAsync(id, includeItems: true, cancellationToken);

        if (entity.Status != ActualVolumeStatusConstants.Reconciled)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                $"Chỉ có thể khóa kỳ sản lượng sau khi đã xác nhận đối soát (hiện tại: {ActualVolumeStatusConstants.GetVietnameseLabel(entity.Status)}).");
        }

        EnsureRowVersionMatches(entity, request?.ExpectedRowVersion);
        EnsureContractNotCancelled(entity.Contract);

        if (entity.Items.Count == 0)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                "Không thể khóa kỳ sản lượng khi chưa có dòng dịch vụ nào.");
        }

        var nowUtc = dateTimeProvider.UtcNow;
        var actorDisplay = currentUserService.ActorDisplay;
        var previousStatus = entity.Status;

        entity.Status = ActualVolumeStatusConstants.Locked;
        entity.LockedBy = actorDisplay;
        entity.LockedAt = nowUtc;
        entity.UpdatedBy = actorDisplay;
        entity.UpdatedAt = nowUtc;
        entity.RowVersion += 1;

        var note = string.IsNullOrWhiteSpace(request?.Note)
            ? $"Khóa kỳ sản lượng {entity.BillingPeriod} cho hợp đồng '{entity.Contract.ContractCode}'."
            : request.Note.Trim();

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.ActualVolume,
            EntityId = entity.Id,
            EntityCode = entity.VolumeCode,
            Action = AuditActionConstants.Actions.LockPeriod,
            PreviousStatus = previousStatus,
            NewStatus = entity.Status,
            NewValues = new { status = entity.Status, lockedBy = actorDisplay, lockedAt = nowUtc, note },
            Note = note
        });

        await SaveWithConcurrencyGuardAsync(transaction, cancellationToken);
        return await GetByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<ActualVolumeDetailResponse> UnlockAsync(
        Guid id,
        UnlockActualVolumeRequest? request,
        CancellationToken cancellationToken = default)
    {
        var role = currentUserService.Role ?? string.Empty;
        if (!IsRole(role, RoleConstants.Management, RoleConstants.Admin))
        {
            throw new DomainException(
                "FORBIDDEN",
                "Chỉ Ban Giám đốc hoặc Quản trị hệ thống mới có quyền mở khóa kỳ sản lượng đã khóa.");
        }

        var trimmedReason = request?.Reason?.Trim() ?? string.Empty;
        if (trimmedReason.Length < MinUnlockReasonLength)
        {
            throw new DomainException(
                "VOLUME_UNLOCK_REASON_REQUIRED",
                $"Bắt buộc nhập lý do mở khóa kỳ sản lượng tối thiểu {MinUnlockReasonLength} ký tự.");
        }

        if (trimmedReason.Length > 1000)
        {
            throw new DomainException(
                "VOLUME_UNLOCK_REASON_REQUIRED",
                "Lý do mở khóa kỳ sản lượng không được vượt quá 1000 ký tự.");
        }

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var entity = await LockAndLoadRecordAsync(id, includeItems: false, cancellationToken);

        if (entity.Status != ActualVolumeStatusConstants.Locked)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                "Chỉ có thể mở khóa bản ghi sản lượng đang ở trạng thái Đã khóa kỳ.");
        }

        if (entity.IsBilled)
        {
            throw new DomainException(
                "VOLUME_ALREADY_BILLED",
                $"Kỳ sản lượng '{entity.VolumeCode}' đã được sử dụng để lập bảng thanh toán nên không thể mở khóa.");
        }

        EnsureRowVersionMatches(entity, request?.ExpectedRowVersion);

        var nowUtc = dateTimeProvider.UtcNow;
        var actorDisplay = currentUserService.ActorDisplay;
        var previousStatus = entity.Status;
        var oldValues = new
        {
            status = entity.Status,
            reconciledBy = entity.ReconciledBy,
            reconciledAt = entity.ReconciledAt,
            lockedBy = entity.LockedBy,
            lockedAt = entity.LockedAt,
            unlockCount = entity.UnlockCount
        };

        // Đưa về Draft và đặt lại cờ đối soát/khóa kỳ để bắt buộc đi lại đầy đủ chu trình Draft -> Reconciled -> Locked
        entity.Status = ActualVolumeStatusConstants.Draft;
        entity.ReconciledBy = null;
        entity.ReconciledAt = null;
        entity.LockedBy = null;
        entity.LockedAt = null;
        entity.UnlockedBy = actorDisplay;
        entity.UnlockedAt = nowUtc;
        entity.UnlockReason = trimmedReason;
        entity.UnlockCount += 1;
        entity.UpdatedBy = actorDisplay;
        entity.UpdatedAt = nowUtc;
        entity.RowVersion += 1;

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.ActualVolume,
            EntityId = entity.Id,
            EntityCode = entity.VolumeCode,
            Action = AuditActionConstants.Actions.UnlockPeriod,
            PreviousStatus = previousStatus,
            NewStatus = entity.Status,
            OldValues = oldValues,
            NewValues = new
            {
                status = entity.Status,
                unlockedBy = actorDisplay,
                unlockedAt = nowUtc,
                unlockReason = trimmedReason,
                unlockCount = entity.UnlockCount
            },
            Note = trimmedReason
        });

        Guid? creatorUserId = null;
        var employeeCode = ContractLifecycleService.ExtractEmployeeCode(entity.CreatedBy);
        if (!string.IsNullOrWhiteSpace(employeeCode))
        {
            creatorUserId = await dbContext.Users
                .AsNoTracking()
                .Where(u => u.EmployeeCode.ToUpper() == employeeCode.ToUpperInvariant())
                .Select(u => (Guid?)u.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        outboxService.Enqueue(new OutboxEventInput
        {
            EventType = OutboxEventTypes.ActualVolumeUnlocked,
            AggregateType = OutboxAggregateTypes.ActualVolumeRecord,
            AggregateId = entity.Id,
            IdempotencyKey = $"vol-unlock:{entity.Id:N}:{entity.UnlockCount}",
            Payload = new ActualVolumeUnlockedOutboxPayload
            {
                ActualVolumeRecordId = entity.Id,
                VolumeCode = entity.VolumeCode,
                ContractCode = entity.Contract.ContractCode,
                BillingPeriod = entity.BillingPeriod,
                RecipientUserId = creatorUserId,
                CreatedBy = entity.CreatedBy,
                UnlockedByName = actorDisplay,
                Reason = trimmedReason,
                UnlockCount = entity.UnlockCount
            }
        });

        await SaveWithConcurrencyGuardAsync(transaction, cancellationToken);
        return await GetByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<ContractSuggestedServicesResponse> GetSuggestedServicesAsync(
        Guid contractId,
        DateOnly? asOfDate = null,
        CancellationToken cancellationToken = default)
    {
        var contract = await dbContext.Contracts
            .AsNoTracking()
            .Where(c => c.Id == contractId)
            .Select(c => new { c.Id, c.ContractCode, c.CustomerId })
            .FirstOrDefaultAsync(cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{contractId}'.");
        }

        var targetDate = asOfDate ?? dateTimeProvider.TodayVietnam;

        var effectivePriceLists = await dbContext.PriceLists
            .AsNoTracking()
            .Include(p => p.Items)
            .Where(p =>
                p.Status == PriceListStatusConstants.Effective &&
                p.ValidFrom <= targetDate &&
                p.ValidTo >= targetDate &&
                ((p.ScopeType == PriceListScopeTypes.Contract && p.ContractId == contract.Id) ||
                 (p.ScopeType == PriceListScopeTypes.Customer && p.CustomerId == contract.CustomerId && p.ContractId == null)))
            .ToListAsync(cancellationToken);

        // Quy tắc ưu tiên phân giải đơn giá theo (ServiceCategory, ServiceCode): Bảng giá Hợp đồng (Contract) > Bảng giá Khách hàng (Customer)
        var orderedPriceLists = effectivePriceLists
            .OrderBy(p => string.Equals(p.ScopeType, PriceListScopeTypes.Contract, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenByDescending(p => p.VersionNumber)
            .ThenByDescending(p => p.ValidFrom)
            .ThenBy(p => p.PriceListCode, StringComparer.Ordinal)
            .ToList();

        var resolvedMap = new Dictionary<(string Category, string Code), (int ScopeRank, int SortOrder, SuggestedServiceItemResponse Item)>();

        foreach (var pl in orderedPriceLists)
        {
            var isContractScope = string.Equals(pl.ScopeType, PriceListScopeTypes.Contract, StringComparison.OrdinalIgnoreCase);
            var scopeRank = isContractScope ? 0 : 1;
            var source = isContractScope ? PriceListScopeTypes.Contract : PriceListScopeTypes.Customer;
            var sourceLabel = isContractScope ? "Bảng giá hợp đồng" : "Bảng giá khách hàng";
            var normalizedCategory = pl.ServiceCategory.Trim().ToUpperInvariant();

            foreach (var item in pl.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.ServiceCode, StringComparer.OrdinalIgnoreCase))
            {
                var key = (normalizedCategory, item.ServiceCode.Trim().ToUpperInvariant());
                if (resolvedMap.ContainsKey(key))
                {
                    continue;
                }

                resolvedMap[key] = (
                    scopeRank,
                    item.SortOrder,
                    new SuggestedServiceItemResponse
                    {
                        ServiceCode = item.ServiceCode,
                        ServiceName = item.ServiceName,
                        ServiceCategory = pl.ServiceCategory,
                        ServiceCategoryName = ServiceCategories.GetDisplayName(pl.ServiceCategory),
                        UnitOfMeasure = item.UnitOfMeasure,
                        UnitDisplayName = UnitOfMeasures.GetDisplayName(item.UnitOfMeasure),
                        UnitPrice = item.UnitPrice,
                        VatRate = item.VatRate,
                        PriceListId = pl.Id,
                        PriceListCode = pl.PriceListCode,
                        PriceListItemId = item.Id,
                        Source = source,
                        SourceLabel = sourceLabel
                    });
            }
        }

        if (resolvedMap.Count > 0)
        {
            var suggested = resolvedMap.Values
                .OrderBy(x => x.ScopeRank)
                .ThenBy(x => x.Item.ServiceCategory, StringComparer.Ordinal)
                .ThenBy(x => x.SortOrder)
                .ThenBy(x => x.Item.ServiceCode, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.Item)
                .ToList();

            return new ContractSuggestedServicesResponse
            {
                ContractId = contract.Id,
                ContractCode = contract.ContractCode,
                CustomerId = contract.CustomerId,
                AsOfDate = targetDate,
                HasEffectivePriceList = true,
                Items = suggested
            };
        }

        var fallbackItems = ServiceCatalogDefaults.Items
            .Select(t => new SuggestedServiceItemResponse
            {
                ServiceCode = t.ServiceCode,
                ServiceName = t.ServiceName,
                ServiceCategory = t.ServiceCategory,
                ServiceCategoryName = ServiceCategories.GetDisplayName(t.ServiceCategory),
                UnitOfMeasure = t.UnitOfMeasure,
                UnitDisplayName = UnitOfMeasures.GetDisplayName(t.UnitOfMeasure),
                UnitPrice = null,
                VatRate = t.DefaultVatRate,
                PriceListId = null,
                PriceListCode = null,
                PriceListItemId = null,
                Source = "Catalog",
                SourceLabel = "Danh mục chuẩn"
            })
            .ToList();

        return new ContractSuggestedServicesResponse
        {
            ContractId = contract.Id,
            ContractCode = contract.ContractCode,
            CustomerId = contract.CustomerId,
            AsOfDate = targetDate,
            HasEffectivePriceList = false,
            Items = fallbackItems
        };
    }

    private async Task<ActualVolumeRecord> LockAndLoadRecordAsync(
        Guid id,
        bool includeItems,
        CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM actual_volume_records WHERE id = {id} FOR UPDATE",
                cancellationToken);
        }

        IQueryable<ActualVolumeRecord> query = dbContext.ActualVolumeRecords
            .Include(x => x.Contract);

        if (includeItems)
        {
            query = query.Include(x => x.Items);
        }

        var entity = await query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            throw new DomainException(
                "ACTUAL_VOLUME_NOT_FOUND",
                $"Không tìm thấy bản ghi sản lượng thực tế với mã định danh '{id}'.");
        }

        return entity;
    }

    private async Task AcquireContractPeriodLockAsync(
        Guid contractId,
        string billingPeriod,
        CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsNpgsql())
        {
            return;
        }

        var raw = $"ACTVOL:{contractId:N}:{billingPeriod}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        var lockKey = BitConverter.ToInt64(hash, 0);

        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({lockKey})",
            cancellationToken);
    }

    private async Task ValidatePriceListItemReferencesAsync(
        IReadOnlyList<NormalizedActualVolumeItem> items,
        CancellationToken cancellationToken)
    {
        var referencedIds = items
            .Where(i => i.PriceListItemId.HasValue)
            .Select(i => i.PriceListItemId!.Value)
            .Distinct()
            .ToList();

        if (referencedIds.Count == 0)
        {
            return;
        }

        var existingCount = await dbContext.PriceListItems
            .AsNoTracking()
            .CountAsync(x => referencedIds.Contains(x.Id), cancellationToken);

        if (existingCount != referencedIds.Count)
        {
            throw new DomainException(
                "PRICE_LIST_NOT_FOUND",
                "Một hoặc nhiều hạng mục bảng giá tham chiếu không tồn tại trong hệ thống.");
        }
    }

    private async Task SaveWithConcurrencyGuardAsync(
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Bản ghi sản lượng vừa được xử lý đồng thời bởi người dùng khác. Vui lòng tải lại và thử lại.");
        }
    }

    private static void EnsurePeriodWithinContractAndMonthIntersection(
        DateOnly periodFrom,
        DateOnly periodTo,
        DateOnly monthStart,
        DateOnly monthEnd,
        Contract contract)
    {
        var allowedStart = monthStart > contract.EffectiveFrom ? monthStart : contract.EffectiveFrom;
        var allowedEnd = monthEnd < contract.EffectiveTo ? monthEnd : contract.EffectiveTo;

        if (allowedStart > allowedEnd)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                $"Hợp đồng '{contract.ContractCode}' ({contract.EffectiveFrom:dd/MM/yyyy} - {contract.EffectiveTo:dd/MM/yyyy}) không có hiệu lực trong kỳ tháng {monthStart:MM/yyyy}.");
        }

        if (periodFrom < allowedStart || periodTo > allowedEnd)
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                $"Khoảng ngày sản lượng ({periodFrom:dd/MM/yyyy} - {periodTo:dd/MM/yyyy}) phải nằm trọn trong khoảng hợp lệ {allowedStart:dd/MM/yyyy} - {allowedEnd:dd/MM/yyyy}.");
        }
    }

    private static void EnsureContractNotCancelled(Contract contract)
    {
        if (string.Equals(contract.Status, ContractStatusConstants.Cancelled, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "VOLUME_STATUS_TRANSITION_INVALID",
                $"Hợp đồng '{contract.ContractCode}' đã bị hủy nên không thể đối soát hoặc khóa kỳ sản lượng.");
        }
    }

    private static void EnsureRowVersionMatches(ActualVolumeRecord entity, int? expectedRowVersion)
    {
        if (expectedRowVersion.HasValue && entity.RowVersion != expectedRowVersion.Value)
        {
            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Bản ghi sản lượng vừa bị cập nhật đồng thời. Vui lòng tải lại trang và thử lại.");
        }
    }

    private static bool IsRole(string currentRole, params string[] allowedRoles) =>
        allowedRoles.Any(r => string.Equals(currentRole, r, StringComparison.OrdinalIgnoreCase));

    private static string FormatQuantitySummary(IEnumerable<ActualVolumeItem> items)
    {
        var parts = items
            .GroupBy(i => i.UnitOfMeasure)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var total = g.Sum(x => x.Quantity);
                var formatted = total % 1 == 0
                    ? total.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))
                    : total.ToString("0.###", CultureInfo.GetCultureInfo("vi-VN"));
                return $"{formatted} {UnitOfMeasures.GetDisplayName(g.Key)}";
            })
            .ToList();

        return parts.Count == 0 ? "0 hạng mục" : string.Join(", ", parts);
    }

    private static object BuildAuditSnapshot(ActualVolumeRecord entity, IEnumerable<ActualVolumeItem>? overrideItems = null)
    {
        var items = (overrideItems ?? entity.Items).ToList();
        return new
        {
            volumeCode = entity.VolumeCode,
            contractId = entity.ContractId,
            customerId = entity.CustomerId,
            billingPeriod = entity.BillingPeriod,
            periodFrom = entity.PeriodFrom,
            periodTo = entity.PeriodTo,
            status = entity.Status,
            notes = entity.Notes,
            itemCount = items.Count,
            items = items
                .OrderBy(i => i.SortOrder)
                .Select(i => new
                {
                    serviceCode = i.ServiceCode,
                    serviceName = i.ServiceName,
                    serviceCategory = i.ServiceCategory,
                    unitOfMeasure = i.UnitOfMeasure,
                    quantity = i.Quantity,
                    operationDate = i.OperationDate,
                    referenceNo = i.ReferenceNo
                })
                .ToList()
        };
    }
}
