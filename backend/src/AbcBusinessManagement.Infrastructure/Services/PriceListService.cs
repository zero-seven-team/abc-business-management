using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.PriceLists;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Application.PriceLists;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class PriceListService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    IWorkflowEngineService workflowEngineService,
    IDocumentCodeGenerator documentCodeGenerator,
    IDateTimeProvider dateTimeProvider) : IPriceListService
{
    public async Task<PagedResult<PriceListSummaryResponse>> GetPriceListsAsync(
        PriceListQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => query.PageSize
        };

        var dbQuery = dbContext.PriceLists
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Contract)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            dbQuery = dbQuery.Where(x =>
                EF.Functions.ILike(x.PriceListCode, pattern) ||
                EF.Functions.ILike(x.Name, pattern) ||
                EF.Functions.ILike(x.Customer.CompanyName, pattern) ||
                EF.Functions.ILike(x.Customer.CustomerCode, pattern) ||
                (x.Contract != null && EF.Functions.ILike(x.Contract.ContractCode, pattern)));
        }

        if (query.CustomerId.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.CustomerId == query.CustomerId.Value);
        }

        if (query.ContractId.HasValue)
        {
            dbQuery = dbQuery.Where(x => x.ContractId == query.ContractId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.ScopeType) && PriceListScopeTypes.IsValid(query.ScopeType))
        {
            var normalizedScope = PriceListScopeTypes.Normalize(query.ScopeType);
            dbQuery = dbQuery.Where(x => x.ScopeType == normalizedScope);
        }

        if (!string.IsNullOrWhiteSpace(query.ServiceCategory) && ServiceCategories.IsValid(query.ServiceCategory))
        {
            var normalizedCategory = ServiceCategories.Normalize(query.ServiceCategory);
            dbQuery = dbQuery.Where(x => x.ServiceCategory == normalizedCategory);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var normalizedStatus = query.Status.Trim();
            dbQuery = dbQuery.Where(x => x.Status == normalizedStatus);
        }

        var totalItems = await dbQuery.CountAsync(cancellationToken);

        var isAsc = string.Equals(query.SortDir, "asc", StringComparison.OrdinalIgnoreCase);
        dbQuery = (query.SortBy?.Trim().ToLowerInvariant()) switch
        {
            "pricelistcode" or "code" => isAsc ? dbQuery.OrderBy(x => x.PriceListCode) : dbQuery.OrderByDescending(x => x.PriceListCode),
            "name" => isAsc ? dbQuery.OrderBy(x => x.Name) : dbQuery.OrderByDescending(x => x.Name),
            "validfrom" => isAsc ? dbQuery.OrderBy(x => x.ValidFrom) : dbQuery.OrderByDescending(x => x.ValidFrom),
            "validto" => isAsc ? dbQuery.OrderBy(x => x.ValidTo) : dbQuery.OrderByDescending(x => x.ValidTo),
            "status" => isAsc ? dbQuery.OrderBy(x => x.Status) : dbQuery.OrderByDescending(x => x.Status),
            _ => isAsc ? dbQuery.OrderBy(x => x.CreatedAt) : dbQuery.OrderByDescending(x => x.CreatedAt)
        };

        var rows = await dbQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.PriceListCode,
                x.Name,
                x.ScopeType,
                x.CustomerId,
                CustomerCode = x.Customer.CustomerCode,
                CustomerName = x.Customer.CompanyName,
                x.ContractId,
                ContractCode = x.Contract != null ? x.Contract.ContractCode : null,
                x.ServiceCategory,
                x.VersionNumber,
                x.ValidFrom,
                x.ValidTo,
                x.Currency,
                x.Status,
                ItemCount = x.Items.Count,
                x.IsReferencedByBilling,
                x.CreatedBy,
                x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var activeWorkflowIds = rows
            .Where(x => x.Status is PriceListStatusConstants.Submitted or PriceListStatusConstants.UnderReview)
            .Select(x => x.Id)
            .ToList();

        var holderMap = new Dictionary<Guid, (int CurrentStepOrder, int TotalSteps, string StepName, string AssigneeName)>();
        if (activeWorkflowIds.Count > 0)
        {
            var instances = await dbContext.WorkflowInstances
                .AsNoTracking()
                .Include(w => w.Steps)
                .Where(w =>
                    w.DocumentTypeCode == DocumentTypeCodes.PriceList &&
                    w.Status == WorkflowInstanceStatuses.InProgress &&
                    activeWorkflowIds.Contains(w.DocumentId))
                .ToListAsync(cancellationToken);

            foreach (var instance in instances)
            {
                var currentStep = instance.Steps
                    .FirstOrDefault(s => s.StepOrder == instance.CurrentStepOrder)
                    ?? instance.Steps.FirstOrDefault(s => s.Status == WorkflowStepStatuses.InProgress);

                if (currentStep is not null)
                {
                    holderMap[instance.DocumentId] = (
                        currentStep.StepOrder,
                        instance.Steps.Count,
                        currentStep.StepName,
                        currentStep.AssigneeName);
                }
            }
        }

        var items = rows.Select(x =>
        {
            holderMap.TryGetValue(x.Id, out var holder);
            var hasHolder = holder.TotalSteps > 0;
            return new PriceListSummaryResponse
            {
                Id = x.Id,
                PriceListCode = x.PriceListCode,
                Name = x.Name,
                ScopeType = x.ScopeType,
                CustomerId = x.CustomerId,
                CustomerCode = x.CustomerCode,
                CustomerName = x.CustomerName,
                ContractId = x.ContractId,
                ContractCode = x.ContractCode,
                ServiceCategory = x.ServiceCategory,
                ServiceCategoryName = ServiceCategories.GetDisplayName(x.ServiceCategory),
                VersionNumber = x.VersionNumber,
                ValidFrom = x.ValidFrom,
                ValidTo = x.ValidTo,
                Currency = x.Currency,
                Status = x.Status,
                ItemCount = x.ItemCount,
                IsReferencedByBilling = x.IsReferencedByBilling,
                CreatedBy = x.CreatedBy,
                CreatedAt = x.CreatedAt,
                CurrentStepOrder = hasHolder ? holder.CurrentStepOrder : null,
                TotalSteps = hasHolder ? holder.TotalSteps : null,
                CurrentStepName = hasHolder ? holder.StepName : null,
                CurrentAssigneeName = hasHolder ? holder.AssigneeName : null
            };
        }).ToList();

        return new PagedResult<PriceListSummaryResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public async Task<PriceListDetailResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.PriceLists
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Contract)
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            throw new DomainException(
                "PRICE_LIST_NOT_FOUND",
                $"Không tìm thấy bảng giá với mã định danh '{id}'.");
        }

        var versions = await dbContext.PriceLists
            .AsNoTracking()
            .Where(x => x.RootPriceListId == entity.RootPriceListId)
            .OrderByDescending(x => x.VersionNumber)
            .Select(x => new PriceListVersionSummaryResponse
            {
                Id = x.Id,
                PriceListCode = x.PriceListCode,
                Name = x.Name,
                VersionNumber = x.VersionNumber,
                ValidFrom = x.ValidFrom,
                ValidTo = x.ValidTo,
                Status = x.Status,
                IsReferencedByBilling = x.IsReferencedByBilling,
                CreatedAt = x.CreatedAt,
                EffectiveAt = x.EffectiveAt,
                SupersededAt = x.SupersededAt
            })
            .ToListAsync(cancellationToken);

        var hasWorkflowInstance = await dbContext.WorkflowInstances
            .AsNoTracking()
            .AnyAsync(
                w => w.DocumentTypeCode == DocumentTypeCodes.PriceList && w.DocumentId == entity.Id,
                cancellationToken);

        var hasOpenVersionInChain = versions.Any(v => PriceListStatusConstants.IsOpenVersion(v.Status));
        var canWrite = CanCurrentUserManagePriceLists();

        return new PriceListDetailResponse
        {
            Id = entity.Id,
            PriceListCode = entity.PriceListCode,
            Name = entity.Name,
            ScopeType = entity.ScopeType,
            CustomerId = entity.CustomerId,
            CustomerCode = entity.Customer.CustomerCode,
            CustomerName = entity.Customer.CompanyName,
            ContractId = entity.ContractId,
            ContractCode = entity.Contract?.ContractCode,
            ContractName = entity.Contract?.ContractName,
            ServiceCategory = entity.ServiceCategory,
            ServiceCategoryName = ServiceCategories.GetDisplayName(entity.ServiceCategory),
            VersionNumber = entity.VersionNumber,
            ParentPriceListId = entity.ParentPriceListId,
            RootPriceListId = entity.RootPriceListId,
            AppliedAddendumId = entity.AppliedAddendumId,
            ValidFrom = entity.ValidFrom,
            ValidTo = entity.ValidTo,
            Currency = entity.Currency,
            Status = entity.Status,
            IsReferencedByBilling = entity.IsReferencedByBilling,
            Notes = entity.Notes,
            CreatedBy = entity.CreatedBy,
            UpdatedBy = entity.UpdatedBy,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
            ApprovedAt = entity.ApprovedAt,
            EffectiveAt = entity.EffectiveAt,
            SupersededAt = entity.SupersededAt,
            RowVersion = entity.RowVersion,
            CanEdit = canWrite && !entity.IsReferencedByBilling && PriceListStatusConstants.IsEditable(entity.Status),
            CanDelete = canWrite && !entity.IsReferencedByBilling && entity.Status == PriceListStatusConstants.Draft && !hasWorkflowInstance,
            CanSubmit = canWrite && !entity.IsReferencedByBilling && PriceListStatusConstants.IsEditable(entity.Status) && entity.Items.Count > 0,
            CanCreateNewVersion = canWrite && PriceListStatusConstants.CanCreateNewVersion(entity.Status) && !hasOpenVersionInChain,
            Items = entity.Items
                .OrderBy(i => i.SortOrder)
                .ThenBy(i => i.ServiceCode)
                .Select(i => new PriceListItemResponse
                {
                    Id = i.Id,
                    ServiceCode = i.ServiceCode,
                    ServiceName = i.ServiceName,
                    UnitOfMeasure = i.UnitOfMeasure,
                    UnitDisplayName = UnitOfMeasures.GetDisplayName(i.UnitOfMeasure),
                    UnitPrice = i.UnitPrice,
                    VatRate = i.VatRate,
                    Description = i.Description,
                    SortOrder = i.SortOrder
                })
                .ToList(),
            Versions = versions
        };
    }

    public async Task<PriceListDetailResponse> CreateAsync(
        CreatePriceListRequest request,
        CancellationToken cancellationToken = default)
    {
        PriceListValidator.ValidateCreateOrUpdate(
            request?.Name,
            request?.ScopeType,
            request?.CustomerId ?? Guid.Empty,
            request?.ContractId,
            request?.ServiceCategory,
            request?.ValidFrom ?? default,
            request?.ValidTo ?? default,
            request?.Notes,
            request?.Items,
            out var trimmedName,
            out var normalizedScopeType,
            out var normalizedCategory,
            out var trimmedNotes,
            out var normalizedItems);

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        await PriceListOverlapHelper.AcquireScopeLockAsync(
            dbContext,
            request!.CustomerId,
            request.ContractId,
            normalizedCategory,
            cancellationToken);

        await ValidateCustomerAndContractScopeAsync(
            request.CustomerId,
            normalizedScopeType,
            request.ContractId,
            request.ValidFrom,
            request.ValidTo,
            cancellationToken);

        var newId = Guid.NewGuid();
        await PriceListOverlapHelper.EnsureNoIndependentOverlapAsync(
            dbContext,
            request.CustomerId,
            request.ContractId,
            normalizedCategory,
            request.ValidFrom,
            request.ValidTo,
            currentRootPriceListId: newId,
            excludePriceListId: null,
            includeApproved: true,
            cancellationToken);

        var code = await documentCodeGenerator.GenerateNextCodeAsync(
            DocumentTypeCodes.PriceList,
            "BG",
            cancellationToken);

        var nowUtc = dateTimeProvider.UtcNow;
        var actorDisplay = currentUserService.ActorDisplay;

        var entity = new PriceList
        {
            Id = newId,
            PriceListCode = code,
            Name = trimmedName,
            ScopeType = normalizedScopeType,
            CustomerId = request.CustomerId,
            ContractId = request.ContractId,
            ServiceCategory = normalizedCategory,
            VersionNumber = 1,
            ParentPriceListId = null,
            RootPriceListId = newId,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            Currency = AuditConstants.DefaultCurrency,
            Status = PriceListStatusConstants.Draft,
            IsReferencedByBilling = false,
            Notes = trimmedNotes,
            CreatedBy = actorDisplay,
            CreatedAt = nowUtc,
            RowVersion = 1,
            Items = normalizedItems.Select(i => new PriceListItem
            {
                Id = Guid.NewGuid(),
                PriceListId = newId,
                ServiceCode = i.ServiceCode,
                ServiceName = i.ServiceName,
                UnitOfMeasure = i.UnitOfMeasure,
                UnitPrice = i.UnitPrice,
                VatRate = i.VatRate,
                Description = i.Description,
                SortOrder = i.SortOrder,
                CreatedAt = nowUtc
            }).ToList()
        };

        dbContext.PriceLists.Add(entity);

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.PriceList,
            EntityId = entity.Id,
            EntityCode = entity.PriceListCode,
            Action = AuditActionConstants.Actions.Create,
            PreviousStatus = null,
            NewStatus = entity.Status,
            NewValues = BuildAuditSnapshot(entity),
            Note = $"Tạo mới bảng giá '{entity.Name}' ({ServiceCategories.GetDisplayName(entity.ServiceCategory)})."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == "23P01")
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException(
                "PRICE_LIST_OVERLAP_CONFLICT",
                "Thời gian hiệu lực của bảng giá bị chồng lấn với bảng giá khác cùng phạm vi và nhóm dịch vụ.");
        }

        return await GetByIdAsync(entity.Id, cancellationToken);
    }

    public async Task<PriceListDetailResponse> UpdateAsync(
        Guid id,
        UpdatePriceListRequest request,
        CancellationToken cancellationToken = default)
    {
        PriceListValidator.ValidateCreateOrUpdate(
            request?.Name,
            request?.ScopeType,
            request?.CustomerId ?? Guid.Empty,
            request?.ContractId,
            request?.ServiceCategory,
            request?.ValidFrom ?? default,
            request?.ValidTo ?? default,
            request?.Notes,
            request?.Items,
            out var trimmedName,
            out var normalizedScopeType,
            out var normalizedCategory,
            out var trimmedNotes,
            out var normalizedItems);

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM price_lists WHERE id = {id} FOR UPDATE",
                cancellationToken);
        }

        var entity = await dbContext.PriceLists
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            throw new DomainException(
                "PRICE_LIST_NOT_FOUND",
                $"Không tìm thấy bảng giá với mã định danh '{id}'.");
        }

        // Quy tắc PRC-05: Bảng giá đã tham chiếu tính phí không được sửa trực tiếp
        if (entity.IsReferencedByBilling)
        {
            throw new DomainException(
                "PRICE_LIST_BILLING_LOCKED",
                $"Bảng giá '{entity.PriceListCode}' đã được sử dụng để lập bảng thanh toán nên không được sửa trực tiếp. Vui lòng tạo phiên bản mới.");
        }

        // Quy tắc PRC-06: Cho phép sửa khi Draft, RevisionRequested hoặc Rejected
        if (!PriceListStatusConstants.IsEditable(entity.Status))
        {
            throw new DomainException(
                "PRICE_LIST_EDIT_FORBIDDEN",
                $"Bảng giá '{entity.PriceListCode}' đang ở trạng thái '{PriceListStatusConstants.GetVietnameseLabel(entity.Status)}' nên không được chỉnh sửa trực tiếp.");
        }

        if (request!.ExpectedRowVersion.HasValue && entity.RowVersion != request.ExpectedRowVersion.Value)
        {
            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Bảng giá vừa được cập nhật bởi phiên làm việc khác. Vui lòng tải lại dữ liệu trước khi lưu.");
        }

        if (entity.VersionNumber > 1 &&
            (!string.Equals(entity.ScopeType, normalizedScopeType, StringComparison.OrdinalIgnoreCase) ||
             entity.CustomerId != request.CustomerId ||
             entity.ContractId != request.ContractId ||
             !string.Equals(entity.ServiceCategory, normalizedCategory, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                "PRICE_LIST_SCOPE_INVALID",
                "Phiên bản kế tiếp của bảng giá không được thay đổi khách hàng, hợp đồng hoặc nhóm dịch vụ so với phiên bản gốc.");
        }

        await PriceListOverlapHelper.AcquireScopeLockAsync(
            dbContext,
            request.CustomerId,
            request.ContractId,
            normalizedCategory,
            cancellationToken);

        await ValidateCustomerAndContractScopeAsync(
            request.CustomerId,
            normalizedScopeType,
            request.ContractId,
            request.ValidFrom,
            request.ValidTo,
            cancellationToken);

        await PriceListOverlapHelper.EnsureNoIndependentOverlapAsync(
            dbContext,
            request.CustomerId,
            request.ContractId,
            normalizedCategory,
            request.ValidFrom,
            request.ValidTo,
            currentRootPriceListId: entity.RootPriceListId,
            excludePriceListId: entity.Id,
            includeApproved: true,
            cancellationToken);

        var oldSnapshot = BuildAuditSnapshot(entity);
        var previousStatus = entity.Status;
        var nowUtc = dateTimeProvider.UtcNow;

        // Tách các dòng cũ khỏi ChangeTracker trước khi xóa trực tiếp bằng ExecuteDeleteAsync
        // để tránh EF Core phát sinh câu lệnh DELETE lặp lại gây DbUpdateConcurrencyException
        foreach (var existingItem in entity.Items.ToList())
        {
            dbContext.Entry(existingItem).State = EntityState.Detached;
        }
        entity.Items.Clear();

        // Xóa trực tiếp các dòng cũ trong cùng transaction để tránh đụng unique (price_list_id, service_code)
        await dbContext.PriceListItems
            .Where(x => x.PriceListId == entity.Id)
            .ExecuteDeleteAsync(cancellationToken);

        entity.Name = trimmedName;
        entity.ScopeType = normalizedScopeType;
        entity.CustomerId = request.CustomerId;
        entity.ContractId = request.ContractId;
        entity.ServiceCategory = normalizedCategory;
        entity.ValidFrom = request.ValidFrom;
        entity.ValidTo = request.ValidTo;
        entity.Notes = trimmedNotes;
        entity.UpdatedBy = currentUserService.ActorDisplay;
        entity.UpdatedAt = nowUtc;
        entity.RowVersion += 1;

        // PRC-06: Khi chỉnh sửa bảng giá đang Rejected, đưa về Bản nháp để hoàn thiện trước khi gửi duyệt vòng mới
        if (string.Equals(previousStatus, PriceListStatusConstants.Rejected, StringComparison.OrdinalIgnoreCase))
        {
            entity.Status = PriceListStatusConstants.Draft;
        }

        var replacementItems = normalizedItems.Select(i => new PriceListItem
        {
            Id = Guid.NewGuid(),
            PriceListId = entity.Id,
            ServiceCode = i.ServiceCode,
            ServiceName = i.ServiceName,
            UnitOfMeasure = i.UnitOfMeasure,
            UnitPrice = i.UnitPrice,
            VatRate = i.VatRate,
            Description = i.Description,
            SortOrder = i.SortOrder,
            CreatedAt = nowUtc
        }).ToList();

        dbContext.PriceListItems.AddRange(replacementItems);

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.PriceList,
            EntityId = entity.Id,
            EntityCode = entity.PriceListCode,
            Action = AuditActionConstants.Actions.Update,
            PreviousStatus = previousStatus,
            NewStatus = entity.Status,
            OldValues = oldSnapshot,
            NewValues = BuildAuditSnapshot(entity, replacementItems),
            Note = string.Equals(previousStatus, PriceListStatusConstants.Rejected, StringComparison.OrdinalIgnoreCase)
                ? "Chỉnh sửa bảng giá bị từ chối và đưa về Bản nháp để chuẩn bị gửi duyệt lại."
                : "Cập nhật thông tin và danh mục đơn giá của bảng giá."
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
                "Bảng giá vừa bị thay đổi đồng thời. Vui lòng tải lại trang và thử lại.");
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

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM price_lists WHERE id = {id} FOR UPDATE",
                cancellationToken);
        }

        var entity = await dbContext.PriceLists
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            throw new DomainException(
                "PRICE_LIST_NOT_FOUND",
                $"Không tìm thấy bảng giá với mã định danh '{id}'.");
        }

        if (entity.IsReferencedByBilling)
        {
            throw new DomainException(
                "PRICE_LIST_BILLING_LOCKED",
                $"Bảng giá '{entity.PriceListCode}' đã tham chiếu tính phí nên không thể xóa.");
        }

        var hasWorkflowInstance = await dbContext.WorkflowInstances
            .AsNoTracking()
            .AnyAsync(
                w => w.DocumentTypeCode == DocumentTypeCodes.PriceList && w.DocumentId == entity.Id,
                cancellationToken);

        if (entity.Status != PriceListStatusConstants.Draft || hasWorkflowInstance)
        {
            throw new DomainException(
                "PRICE_LIST_DELETE_FORBIDDEN",
                $"Không thể xóa bảng giá '{entity.PriceListCode}' ở trạng thái '{PriceListStatusConstants.GetVietnameseLabel(entity.Status)}' hoặc đã từng gửi duyệt.");
        }

        var oldSnapshot = BuildAuditSnapshot(entity);
        dbContext.PriceLists.Remove(entity);

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.PriceList,
            EntityId = entity.Id,
            EntityCode = entity.PriceListCode,
            Action = AuditActionConstants.Actions.Delete,
            PreviousStatus = entity.Status,
            NewStatus = "Deleted",
            OldValues = oldSnapshot,
            Note = $"Xóa bản nháp bảng giá '{entity.PriceListCode}'."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
    }

    public async Task<SubmitPriceListResponse> SubmitAsync(
        Guid id,
        SubmitPriceListRequest? request,
        string? idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var result = await workflowEngineService.SubmitDocumentAsync(
            new SubmitDocumentWorkflowInput
            {
                DocumentTypeCode = DocumentTypeCodes.PriceList,
                DocumentId = id,
                IdempotencyKey = idempotencyKey,
                Note = request?.Note,
                StepAssignees = request?.StepAssignees
            },
            cancellationToken);

        return new SubmitPriceListResponse
        {
            PriceListId = result.DocumentId,
            PriceListCode = result.DocumentCode,
            PriceListStatus = result.DocumentStatus,
            IsIdempotentReplay = result.IsIdempotentReplay,
            WorkflowInstance = result.WorkflowInstance
        };
    }

    public async Task<PriceListDetailResponse> CreateNewVersionAsync(
        Guid id,
        CreatePriceListVersionRequest? request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var source = await dbContext.PriceLists
            .AsNoTracking()
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (source is null)
        {
            throw new DomainException(
                "PRICE_LIST_NOT_FOUND",
                $"Không tìm thấy bảng giá với mã định danh '{id}'.");
        }

        if (!PriceListStatusConstants.CanCreateNewVersion(source.Status))
        {
            throw new DomainException(
                "PRICE_LIST_VERSION_FORBIDDEN",
                $"Chỉ cho phép tạo phiên bản mới từ bảng giá ở trạng thái Đã phê duyệt, Đang hiệu lực, Đã thay thế hoặc Hết hiệu lực.");
        }

        await PriceListOverlapHelper.AcquireScopeLockAsync(
            dbContext,
            source.CustomerId,
            source.ContractId,
            source.ServiceCategory,
            cancellationToken);

        var hasOpenVersion = await dbContext.PriceLists
            .AsNoTracking()
            .AnyAsync(
                p => p.RootPriceListId == source.RootPriceListId &&
                     PriceListStatusConstants.OpenVersionStatuses.Contains(p.Status),
                cancellationToken);

        if (hasOpenVersion)
        {
            throw new DomainException(
                "PRICE_LIST_OPEN_VERSION_EXISTS",
                "Chuỗi bảng giá này hiện đã có một phiên bản mới đang mở (Bản nháp / Chờ duyệt / Đã duyệt chờ hiệu lực). Vui lòng hoàn tất hoặc xóa bản đó trước khi tạo thêm.");
        }

        var validFrom = request?.ValidFrom ?? source.ValidFrom;
        var validTo = request?.ValidTo ?? source.ValidTo;
        if (validFrom > validTo)
        {
            throw new DomainException(
                "PRICE_LIST_SCOPE_INVALID",
                "Ngày bắt đầu hiệu lực của phiên bản mới phải nhỏ hơn hoặc bằng ngày kết thúc.");
        }

        var newName = string.IsNullOrWhiteSpace(request?.Name) ? source.Name : request.Name.Trim();
        if (newName.Length is < 3 or > 250)
        {
            throw new DomainException(
                "PRICE_LIST_SCOPE_INVALID",
                "Tên phiên bản bảng giá mới phải có độ dài từ 3 đến 250 ký tự.");
        }

        var newNotes = string.IsNullOrWhiteSpace(request?.Notes) ? source.Notes : request.Notes.Trim();
        if (newNotes is not null && newNotes.Length > 1000)
        {
            throw new DomainException(
                "PRICE_LIST_SCOPE_INVALID",
                "Ghi chú bảng giá không được vượt quá 1000 ký tự.");
        }

        await ValidateCustomerAndContractScopeAsync(
            source.CustomerId,
            source.ScopeType,
            source.ContractId,
            validFrom,
            validTo,
            cancellationToken);

        // Không được chồng với chuỗi bảng giá độc lập khác; được phép chồng với v1 cùng chuỗi (v1 sẽ chuyển Superseded khi v2 Effective)
        await PriceListOverlapHelper.EnsureNoIndependentOverlapAsync(
            dbContext,
            source.CustomerId,
            source.ContractId,
            source.ServiceCategory,
            validFrom,
            validTo,
            currentRootPriceListId: source.RootPriceListId,
            excludePriceListId: null,
            includeApproved: true,
            cancellationToken);

        var maxVersion = await dbContext.PriceLists
            .AsNoTracking()
            .Where(p => p.RootPriceListId == source.RootPriceListId)
            .MaxAsync(p => p.VersionNumber, cancellationToken);

        var nextVersion = maxVersion + 1;
        var code = await documentCodeGenerator.GenerateNextCodeAsync(
            DocumentTypeCodes.PriceList,
            "BG",
            cancellationToken);

        var newId = Guid.NewGuid();
        var nowUtc = dateTimeProvider.UtcNow;
        var actorDisplay = currentUserService.ActorDisplay;

        var cloned = new PriceList
        {
            Id = newId,
            PriceListCode = code,
            Name = newName,
            ScopeType = source.ScopeType,
            CustomerId = source.CustomerId,
            ContractId = source.ContractId,
            ServiceCategory = source.ServiceCategory,
            VersionNumber = nextVersion,
            ParentPriceListId = source.Id,
            RootPriceListId = source.RootPriceListId,
            ValidFrom = validFrom,
            ValidTo = validTo,
            Currency = AuditConstants.DefaultCurrency,
            Status = PriceListStatusConstants.Draft,
            IsReferencedByBilling = false,
            Notes = newNotes,
            CreatedBy = actorDisplay,
            CreatedAt = nowUtc,
            RowVersion = 1,
            Items = source.Items
                .OrderBy(i => i.SortOrder)
                .Select(i => new PriceListItem
                {
                    Id = Guid.NewGuid(),
                    PriceListId = newId,
                    ServiceCode = i.ServiceCode,
                    ServiceName = i.ServiceName,
                    UnitOfMeasure = i.UnitOfMeasure,
                    UnitPrice = i.UnitPrice,
                    VatRate = i.VatRate,
                    Description = i.Description,
                    SortOrder = i.SortOrder,
                    CreatedAt = nowUtc
                })
                .ToList()
        };

        dbContext.PriceLists.Add(cloned);

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.PriceList,
            EntityId = cloned.Id,
            EntityCode = cloned.PriceListCode,
            Action = AuditActionConstants.Actions.CreateVersion,
            PreviousStatus = source.Status,
            NewStatus = cloned.Status,
            NewValues = new
            {
                priceListCode = cloned.PriceListCode,
                sourcePriceListId = source.Id,
                sourcePriceListCode = source.PriceListCode,
                versionNumber = cloned.VersionNumber,
                validFrom = cloned.ValidFrom,
                validTo = cloned.ValidTo,
                itemCount = cloned.Items.Count
            },
            Note = $"Tạo phiên bản v{cloned.VersionNumber} ({cloned.PriceListCode}) từ bảng giá {source.PriceListCode} (v{source.VersionNumber})."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return await GetByIdAsync(cloned.Id, cancellationToken);
    }

    public ServiceCatalogResponse GetServiceCatalog()
    {
        return new ServiceCatalogResponse
        {
            ServiceCategories = ServiceCategories.All
                .Select(c => new ServiceCatalogOptionResponse
                {
                    Code = c,
                    Name = ServiceCategories.GetDisplayName(c)
                })
                .ToList(),
            UnitsOfMeasure = UnitOfMeasures.All
                .Select(u => new ServiceCatalogOptionResponse
                {
                    Code = u,
                    Name = UnitOfMeasures.GetDisplayName(u)
                })
                .ToList(),
            StandardServices = ServiceCatalogDefaults.Items
                .Select(s => new StandardServiceTemplateResponse
                {
                    ServiceCode = s.ServiceCode,
                    ServiceName = s.ServiceName,
                    ServiceCategory = s.ServiceCategory,
                    ServiceCategoryName = ServiceCategories.GetDisplayName(s.ServiceCategory),
                    UnitOfMeasure = s.UnitOfMeasure,
                    UnitDisplayName = UnitOfMeasures.GetDisplayName(s.UnitOfMeasure),
                    DefaultVatRate = s.DefaultVatRate
                })
                .ToList()
        };
    }

    private async Task ValidateCustomerAndContractScopeAsync(
        Guid customerId,
        string normalizedScopeType,
        Guid? contractId,
        DateOnly validFrom,
        DateOnly validTo,
        CancellationToken cancellationToken)
    {
        var customer = await dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == customerId, cancellationToken);

        if (customer is null)
        {
            throw new DomainException(
                "CUSTOMER_NOT_FOUND",
                $"Không tìm thấy khách hàng với mã định danh '{customerId}'.");
        }

        if (!string.Equals(customer.Status, AuditConstants.ActiveCustomerStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CUSTOMER_INACTIVE",
                $"Khách hàng '{customer.CustomerCode}' hiện đang tạm ngưng hoạt động, không thể lập bảng giá.");
        }

        if (string.Equals(normalizedScopeType, PriceListScopeTypes.Contract, StringComparison.OrdinalIgnoreCase))
        {
            if (!contractId.HasValue)
            {
                throw new DomainException(
                    "PRICE_LIST_SCOPE_INVALID",
                    "Bảng giá áp dụng theo Hợp đồng bắt buộc phải chọn hợp đồng.");
            }

            var contract = await dbContext.Contracts
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == contractId.Value, cancellationToken);

            if (contract is null)
            {
                throw new DomainException(
                    "CONTRACT_NOT_FOUND",
                    $"Không tìm thấy hợp đồng với mã định danh '{contractId.Value}'.");
            }

            if (contract.CustomerId != customerId)
            {
                throw new DomainException(
                    "PRICE_LIST_SCOPE_INVALID",
                    $"Hợp đồng '{contract.ContractCode}' không thuộc khách hàng '{customer.CustomerCode}'.");
            }

            if (contract.Status != ContractStatusConstants.Approved &&
                contract.Status != ContractStatusConstants.Active)
            {
                throw new DomainException(
                    "PRICE_LIST_SCOPE_INVALID",
                    $"Chỉ được lập bảng giá cho hợp đồng ở trạng thái Đã phê duyệt hoặc Đang hiệu lực (hiện tại: {contract.Status}).");
            }

            if (validTo < contract.EffectiveFrom || validFrom > contract.EffectiveTo)
            {
                throw new DomainException(
                    "PRICE_LIST_SCOPE_INVALID",
                    $"Thời gian hiệu lực bảng giá ({validFrom:dd/MM/yyyy} - {validTo:dd/MM/yyyy}) phải giao với thời hạn hiệu lực của hợp đồng '{contract.ContractCode}' ({contract.EffectiveFrom:dd/MM/yyyy} - {contract.EffectiveTo:dd/MM/yyyy}).");
            }
        }
    }

    private bool CanCurrentUserManagePriceLists() =>
        string.Equals(currentUserService.Role, RoleConstants.Sales, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(currentUserService.Role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase);

    private static object BuildAuditSnapshot(PriceList entity, IEnumerable<PriceListItem>? overrideItems = null)
    {
        var items = (overrideItems ?? entity.Items).ToList();
        return new
        {
            priceListCode = entity.PriceListCode,
            name = entity.Name,
            scopeType = entity.ScopeType,
            customerId = entity.CustomerId,
            contractId = entity.ContractId,
            serviceCategory = entity.ServiceCategory,
            versionNumber = entity.VersionNumber,
            validFrom = entity.ValidFrom,
            validTo = entity.ValidTo,
            currency = entity.Currency,
            status = entity.Status,
            isReferencedByBilling = entity.IsReferencedByBilling,
            notes = entity.Notes,
            itemCount = items.Count,
            items = items
                .OrderBy(i => i.SortOrder)
                .Select(i => new
                {
                    serviceCode = i.ServiceCode,
                    serviceName = i.ServiceName,
                    unitOfMeasure = i.UnitOfMeasure,
                    unitPrice = i.UnitPrice,
                    vatRate = i.VatRate
                })
                .ToList()
        };
    }
}
