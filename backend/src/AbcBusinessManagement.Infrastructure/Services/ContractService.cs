using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.Contracts;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Options;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class ContractService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    IWorkflowEngineService workflowEngineService,
    IDocumentCodeGenerator documentCodeGenerator,
    IDateTimeProvider dateTimeProvider,
    IOptions<FileStorageOptions> fileStorageOptions,
    IHostEnvironment hostEnvironment,
    ILogger<ContractService> logger) : IContractService
{
    public async Task<PagedResult<ContractSummaryResponse>> GetContractsAsync(
        ContractQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => query.PageSize
        };

        var contracts = dbContext.Contracts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            contracts = contracts.Where(x =>
                EF.Functions.ILike(x.ContractCode, pattern) ||
                EF.Functions.ILike(x.ContractName, pattern) ||
                EF.Functions.ILike(x.Customer.CompanyName, pattern) ||
                EF.Functions.ILike(x.Customer.CustomerCode, pattern));
        }

        if (query.CustomerId.HasValue)
        {
            contracts = contracts.Where(x => x.CustomerId == query.CustomerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            contracts = contracts.Where(x => EF.Functions.ILike(x.Status, status));
        }

        var totalItems = await contracts.CountAsync(cancellationToken);

        var isAsc = string.Equals(query.SortDir?.Trim(), "asc", StringComparison.OrdinalIgnoreCase);
        var sortBy = query.SortBy?.Trim().ToLowerInvariant() ?? "createdat";

        contracts = (sortBy, isAsc) switch
        {
            ("contractcode", true) => contracts.OrderBy(x => x.ContractCode),
            ("contractcode", false) => contracts.OrderByDescending(x => x.ContractCode),
            ("contractvalue", true) => contracts.OrderBy(x => x.ContractValue).ThenByDescending(x => x.CreatedAt),
            ("contractvalue", false) => contracts.OrderByDescending(x => x.ContractValue).ThenByDescending(x => x.CreatedAt),
            ("effectivefrom", true) => contracts.OrderBy(x => x.EffectiveFrom).ThenByDescending(x => x.CreatedAt),
            ("effectivefrom", false) => contracts.OrderByDescending(x => x.EffectiveFrom).ThenByDescending(x => x.CreatedAt),
            (_, true) => contracts.OrderBy(x => x.CreatedAt).ThenBy(x => x.ContractCode),
            (_, false) => contracts.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.ContractCode)
        };

        var rawItems = await contracts
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.Id,
                x.ContractCode,
                x.ContractName,
                x.CustomerId,
                CustomerCode = x.Customer.CustomerCode,
                CustomerName = x.Customer.CompanyName,
                x.EffectiveFrom,
                x.EffectiveTo,
                x.ContractValue,
                x.Currency,
                x.Status,
                AttachmentCount = x.Attachments.Count,
                x.CreatedBy,
                x.CreatedAt,
                x.UpdatedBy,
                x.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var activeApprovalContractIds = rawItems
            .Where(x =>
                string.Equals(x.Status, ContractStatusConstants.Submitted, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(x.Status, ContractStatusConstants.UnderReview, StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Id)
            .Distinct()
            .ToList();

        var activeWorkflowByContractId = new Dictionary<Guid, ActiveWorkflowSnapshot>();
        if (activeApprovalContractIds.Count > 0)
        {
            var activeSteps = await dbContext.WorkflowStepInstances
                .AsNoTracking()
                .Where(s =>
                    s.WorkflowInstance != null &&
                    s.WorkflowInstance.DocumentTypeCode == DocumentTypeCodes.Contract &&
                    s.WorkflowInstance.Status == WorkflowInstanceStatuses.InProgress &&
                    activeApprovalContractIds.Contains(s.WorkflowInstance.DocumentId) &&
                    s.StepOrder == s.WorkflowInstance.CurrentStepOrder)
                .Select(s => new
                {
                    s.WorkflowInstance!.DocumentId,
                    s.WorkflowInstance!.SubmittedAt,
                    s.WorkflowInstance!.CurrentStepOrder,
                    TotalSteps = s.WorkflowInstance!.Steps.Count,
                    s.StepName,
                    s.AssigneeName
                })
                .ToListAsync(cancellationToken);

            foreach (var group in activeSteps.GroupBy(w => w.DocumentId))
            {
                var latest = group.OrderByDescending(x => x.SubmittedAt).First();
                activeWorkflowByContractId[group.Key] = new ActiveWorkflowSnapshot(
                    latest.CurrentStepOrder,
                    latest.TotalSteps,
                    latest.StepName,
                    latest.AssigneeName);
            }
        }

        var items = rawItems
            .Select(x =>
            {
                activeWorkflowByContractId.TryGetValue(x.Id, out var progress);
                return new ContractSummaryResponse
                {
                    Id = x.Id,
                    ContractCode = x.ContractCode,
                    ContractName = x.ContractName,
                    CustomerId = x.CustomerId,
                    CustomerCode = x.CustomerCode,
                    CustomerName = x.CustomerName,
                    EffectiveFrom = x.EffectiveFrom,
                    EffectiveTo = x.EffectiveTo,
                    ContractValue = x.ContractValue,
                    Currency = x.Currency,
                    Status = x.Status,
                    AttachmentCount = x.AttachmentCount,
                    CreatedBy = x.CreatedBy,
                    CreatedAt = x.CreatedAt,
                    UpdatedBy = x.UpdatedBy,
                    UpdatedAt = x.UpdatedAt,
                    CurrentStepOrder = progress?.CurrentStepOrder,
                    TotalSteps = progress?.TotalSteps,
                    CurrentStepName = progress?.CurrentStepName,
                    CurrentAssigneeName = progress?.CurrentAssigneeName
                };
            })
            .ToList();

        return new PagedResult<ContractSummaryResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public async Task<ContractDetailResponse> CreateDraftAsync(
        CreateContractRequest request,
        CancellationToken cancellationToken = default)
    {
        CreateContractValidator.Validate(request, out var trimmedName, out var trimmedPaymentTerms, out var trimmedServiceTerms);

        var customer = await dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.CustomerId, cancellationToken);

        if (customer is null)
        {
            throw new DomainException(
                "CUSTOMER_NOT_FOUND",
                $"Khách hàng với mã định danh '{request.CustomerId}' không tồn tại trong hệ thống.");
        }

        if (!string.Equals(customer.Status, AuditConstants.ActiveCustomerStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CUSTOMER_INACTIVE",
                $"Khách hàng '{customer.CustomerCode}' hiện đang ngưng hoạt động, không thể tạo hợp đồng mới.");
        }

        var actor = currentUserService.ActorDisplay;
        for (var attempt = 1; attempt <= AuditConstants.MaxContractCodeRetries; attempt++)
        {
            var nextCode = await documentCodeGenerator.GenerateNextCodeAsync(
                DocumentTypeCodes.Contract,
                "HD",
                cancellationToken);
            var now = dateTimeProvider.UtcNow;

            var contract = new Contract
            {
                Id = Guid.NewGuid(),
                ContractCode = nextCode,
                ContractName = trimmedName,
                CustomerId = customer.Id,
                EffectiveFrom = request.EffectiveFrom,
                EffectiveTo = request.EffectiveTo,
                ContractValue = decimal.Round(request.ContractValue, 2),
                Currency = AuditConstants.DefaultCurrency,
                PaymentTerms = trimmedPaymentTerms,
                ServiceTerms = trimmedServiceTerms,
                Status = AuditConstants.DraftStatus,
                CreatedBy = actor,
                CreatedAt = now,
                UpdatedBy = null,
                UpdatedAt = null
            };

            dbContext.Contracts.Add(contract);
            auditLogService.AddEntry(new AuditLogEntryInput
            {
                EntityType = AuditActionConstants.EntityTypes.Contract,
                EntityId = contract.Id,
                EntityCode = contract.ContractCode,
                Action = AuditActionConstants.Actions.Create,
                PreviousStatus = null,
                NewStatus = contract.Status,
                NewValues = CreateSnapshot(contract, customer),
                Note = $"Khởi tạo hợp đồng nháp {contract.ContractCode} cho khách hàng {customer.CustomerCode}."
            });

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                logger.LogInformation(
                    "Created draft contract {ContractCode} ({ContractId}) for customer {CustomerCode} by {Actor}",
                    contract.ContractCode,
                    contract.Id,
                    customer.CustomerCode,
                    actor);

                return MapToDetailResponse(contract, customer, []);
            }
            catch (DbUpdateException ex) when (IsContractCodeUniqueViolation(ex))
            {
                dbContext.Entry(contract).State = EntityState.Detached;
                foreach (var pendingAudit in dbContext.ChangeTracker.Entries<AuditLog>()
                    .Where(e => e.State == EntityState.Added && e.Entity.EntityId == contract.Id)
                    .ToList())
                {
                    pendingAudit.State = EntityState.Detached;
                }

                logger.LogWarning(
                    ex,
                    "Contract code collision detected for {ContractCode} on attempt {Attempt}/{MaxRetries}",
                    nextCode,
                    attempt,
                    AuditConstants.MaxContractCodeRetries);
            }
        }

        throw new DomainException(
            "CONTRACT_CODE_CONFLICT",
            "Hệ thống đang xử lý nhiều yêu cầu tạo hợp đồng đồng thời. Vui lòng thử lại sau giây lát.");
    }

    public async Task<ContractDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var contract = await dbContext.Contracts
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{id}'.");
        }

        var orderedAttachments = contract.Attachments
            .OrderBy(x => x.UploadedAt)
            .ThenBy(x => x.FileName)
            .ToList();

        return MapToDetailResponse(contract, contract.Customer, orderedAttachments);
    }

    public async Task<ContractDetailResponse> UpdateAsync(
        Guid id,
        UpdateContractRequest request,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM contracts WHERE id = {id} FOR UPDATE",
                cancellationToken);
        }

        var contract = await dbContext.Contracts
            .Include(x => x.Customer)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{id}'.");
        }

        if (string.Equals(contract.Status, ContractStatusConstants.Rejected, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CONTRACT_REJECTED_IMMUTABLE",
                $"Hợp đồng '{contract.ContractCode}' đã bị từ chối nên không thể chỉnh sửa trực tiếp. Vui lòng nhân bản để tạo hợp đồng nháp mới.");
        }

        if (!ContractStatusConstants.IsEditable(contract.Status))
        {
            throw new DomainException(
                "CONTRACT_EDIT_FORBIDDEN",
                "Không thể chỉnh sửa hợp đồng ở trạng thái hiện tại. Chỉ được phép chỉnh sửa hợp đồng ở trạng thái Bản nháp hoặc Yêu cầu chỉnh sửa.");
        }

        CreateContractValidator.Validate(request, out var trimmedName, out var trimmedPaymentTerms, out var trimmedServiceTerms);

        var customer = await dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.CustomerId, cancellationToken);

        if (customer is null)
        {
            throw new DomainException(
                "CUSTOMER_NOT_FOUND",
                $"Khách hàng với mã định danh '{request.CustomerId}' không tồn tại trong hệ thống.");
        }

        if (!string.Equals(customer.Status, AuditConstants.ActiveCustomerStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CUSTOMER_INACTIVE",
                $"Khách hàng '{customer.CustomerCode}' hiện đang ngưng hoạt động, không thể gán cho hợp đồng.");
        }

        var oldSnapshot = CreateSnapshot(contract, contract.Customer);
        var actor = currentUserService.ActorDisplay;

        contract.ContractName = trimmedName;
        contract.CustomerId = customer.Id;
        contract.EffectiveFrom = request.EffectiveFrom;
        contract.EffectiveTo = request.EffectiveTo;
        contract.ContractValue = decimal.Round(request.ContractValue, 2);
        contract.Currency = AuditConstants.DefaultCurrency;
        contract.PaymentTerms = trimmedPaymentTerms;
        contract.ServiceTerms = trimmedServiceTerms;
        contract.UpdatedBy = actor;
        contract.UpdatedAt = dateTimeProvider.UtcNow;

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.Contract,
            EntityId = contract.Id,
            EntityCode = contract.ContractCode,
            Action = AuditActionConstants.Actions.Update,
            PreviousStatus = contract.Status,
            NewStatus = contract.Status,
            OldValues = oldSnapshot,
            NewValues = CreateSnapshot(contract, customer),
            Note = string.IsNullOrWhiteSpace(request.Note)
                ? $"Cập nhật thông tin hợp đồng {contract.ContractCode}."
                : request.Note.Trim()
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        logger.LogInformation(
            "Updated contract {ContractCode} ({ContractId}) by {Actor}",
            contract.ContractCode,
            contract.Id,
            actor);

        var orderedAttachments = contract.Attachments
            .OrderBy(x => x.UploadedAt)
            .ThenBy(x => x.FileName)
            .ToList();

        return MapToDetailResponse(contract, customer, orderedAttachments);
    }

    public async Task<SubmitContractResponse> SubmitAsync(
        Guid id,
        SubmitContractRequest? request = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workflowEngineService.SubmitDocumentAsync(
            new SubmitDocumentWorkflowInput
            {
                DocumentTypeCode = DocumentTypeCodes.Contract,
                DocumentId = id,
                IdempotencyKey = idempotencyKey,
                Note = request?.Note,
                StepAssignees = request?.StepAssignees
            },
            cancellationToken);

        return new SubmitContractResponse
        {
            ContractId = result.DocumentId,
            ContractCode = result.DocumentCode,
            ContractStatus = result.DocumentStatus,
            IsIdempotentReplay = result.IsIdempotentReplay,
            WorkflowInstance = result.WorkflowInstance
        };
    }

    public async Task<ContractDetailResponse> CloneAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var source = await dbContext.Contracts
            .AsNoTracking()
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (source is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{id}'.");
        }

        // Quy tắc CTR-04: Chỉ cho phép nhân bản từ hợp đồng đã bị Từ chối
        if (!string.Equals(source.Status, ContractStatusConstants.Rejected, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CONTRACT_CLONE_FORBIDDEN",
                $"Chỉ được phép nhân bản hợp đồng đã bị từ chối. Hợp đồng '{source.ContractCode}' hiện không ở trạng thái cho phép nhân bản.");
        }

        if (source.Customer is null ||
            !string.Equals(source.Customer.Status, AuditConstants.ActiveCustomerStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CUSTOMER_INACTIVE",
                $"Khách hàng '{source.Customer?.CustomerCode}' hiện đang ngưng hoạt động, không thể nhân bản hợp đồng mới.");
        }

        var actor = currentUserService.ActorDisplay;

        for (var attempt = 1; attempt <= AuditConstants.MaxContractCodeRetries; attempt++)
        {
            var nextCode = await documentCodeGenerator.GenerateNextCodeAsync(
                DocumentTypeCodes.Contract,
                "HD",
                cancellationToken);
            var now = dateTimeProvider.UtcNow;

            var cloned = new Contract
            {
                Id = Guid.NewGuid(),
                ContractCode = nextCode,
                ContractName = source.ContractName,
                CustomerId = source.CustomerId,
                EffectiveFrom = source.EffectiveFrom,
                EffectiveTo = source.EffectiveTo,
                ContractValue = source.ContractValue,
                Currency = source.Currency,
                PaymentTerms = source.PaymentTerms,
                ServiceTerms = source.ServiceTerms,
                Status = ContractStatusConstants.Draft,
                CreatedBy = actor,
                CreatedAt = now,
                UpdatedBy = null,
                UpdatedAt = null
            };

            dbContext.Contracts.Add(cloned);
            auditLogService.AddEntry(new AuditLogEntryInput
            {
                EntityType = AuditActionConstants.EntityTypes.Contract,
                EntityId = cloned.Id,
                EntityCode = cloned.ContractCode,
                Action = AuditActionConstants.Actions.Clone,
                PreviousStatus = null,
                NewStatus = cloned.Status,
                NewValues = new
                {
                    sourceContractId = source.Id,
                    sourceContractCode = source.ContractCode,
                    cloned.ContractCode,
                    cloned.ContractName,
                    cloned.CustomerId,
                    source.Customer.CustomerCode,
                    CustomerName = source.Customer.CompanyName,
                    cloned.EffectiveFrom,
                    cloned.EffectiveTo,
                    cloned.ContractValue,
                    cloned.Currency,
                    cloned.Status
                },
                Note = $"Nhân bản hợp đồng nháp {cloned.ContractCode} từ hợp đồng bị từ chối {source.ContractCode}."
            });

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);

                logger.LogInformation(
                    "Cloned rejected contract {SourceCode} ({SourceId}) into draft contract {ClonedCode} ({ClonedId}) by {Actor}",
                    source.ContractCode,
                    source.Id,
                    cloned.ContractCode,
                    cloned.Id,
                    actor);

                return MapToDetailResponse(cloned, source.Customer, []);
            }
            catch (DbUpdateException ex) when (IsContractCodeUniqueViolation(ex))
            {
                dbContext.Entry(cloned).State = EntityState.Detached;
                foreach (var pendingAudit in dbContext.ChangeTracker.Entries<AuditLog>()
                    .Where(e => e.State == EntityState.Added && e.Entity.EntityId == cloned.Id)
                    .ToList())
                {
                    pendingAudit.State = EntityState.Detached;
                }

                logger.LogWarning(
                    ex,
                    "Contract code collision detected while cloning {SourceCode} to {ClonedCode} on attempt {Attempt}/{MaxRetries}",
                    source.ContractCode,
                    nextCode,
                    attempt,
                    AuditConstants.MaxContractCodeRetries);
            }
        }

        throw new DomainException(
            "CONTRACT_CODE_CONFLICT",
            "Hệ thống đang xử lý nhiều yêu cầu cấp mã hợp đồng đồng thời. Vui lòng thử lại sau giây lát.");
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
                $"SELECT id FROM contracts WHERE id = {id} FOR UPDATE",
                cancellationToken);
        }

        var contract = await dbContext.Contracts
            .Include(x => x.Customer)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{id}'.");
        }

        var isDraft = string.Equals(contract.Status, ContractStatusConstants.Draft, StringComparison.OrdinalIgnoreCase);
        var hasWorkflowHistory = await dbContext.WorkflowInstances
            .AsNoTracking()
            .AnyAsync(
                w => w.DocumentTypeCode == DocumentTypeCodes.Contract && w.DocumentId == contract.Id,
                cancellationToken);

        // Quy tắc CTR-06: Cấm xóa hợp đồng Active và chỉ cho phép xóa Bản nháp chưa từng trình duyệt
        if (!isDraft || hasWorkflowHistory)
        {
            throw new DomainException(
                "CONTRACT_DELETE_FORBIDDEN",
                string.Equals(contract.Status, ContractStatusConstants.Active, StringComparison.OrdinalIgnoreCase)
                    ? $"Không thể xóa hợp đồng '{contract.ContractCode}' đang có hiệu lực."
                    : $"Không thể xóa hợp đồng '{contract.ContractCode}'. Chỉ được phép xóa hợp đồng ở trạng thái Bản nháp chưa từng gửi duyệt.");
        }

        var uploadRoot = ContractAttachmentService.ResolveStorageRoot(fileStorageOptions.Value, hostEnvironment);
        var physicalFilesToDelete = new List<string>(contract.Attachments.Count);
        foreach (var attachment in contract.Attachments)
        {
            try
            {
                physicalFilesToDelete.Add(ContractAttachmentService.ResolvePhysicalPath(uploadRoot, attachment.FilePath));
            }
            catch (DomainException)
            {
                // Bỏ qua đường dẫn không hợp lệ để không cản trở quá trình xóa bản ghi hợp đồng nháp
            }
        }

        var oldSnapshot = new
        {
            contract.Id,
            contract.ContractCode,
            contract.ContractName,
            contract.CustomerId,
            contract.Customer.CustomerCode,
            CustomerName = contract.Customer.CompanyName,
            contract.EffectiveFrom,
            contract.EffectiveTo,
            contract.ContractValue,
            contract.Currency,
            contract.PaymentTerms,
            contract.ServiceTerms,
            contract.Status,
            Attachments = contract.Attachments
                .Select(a => new { a.Id, a.FileName, a.FileSize, a.ContentType })
                .ToList()
        };

        var contractCode = contract.ContractCode;
        var contractId = contract.Id;

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.Contract,
            EntityId = contractId,
            EntityCode = contractCode,
            Action = AuditActionConstants.Actions.Delete,
            PreviousStatus = contract.Status,
            NewStatus = null,
            OldValues = oldSnapshot,
            Note = $"Xóa hợp đồng bản nháp {contractCode}."
        });

        dbContext.Contracts.Remove(contract);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        foreach (var filePath in physicalFilesToDelete)
        {
            TryDeletePhysicalFile(filePath);
        }

        TryDeleteEmptyContractFolder(Path.Combine(uploadRoot, contractId.ToString("D")));

        logger.LogInformation(
            "Deleted draft contract {ContractCode} ({ContractId}) by {Actor}",
            contractCode,
            contractId,
            currentUserService.ActorDisplay);
    }

    private void TryDeletePhysicalFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to delete physical attachment file {FilePath} after deleting contract", path);
        }
    }

    private void TryDeleteEmptyContractFolder(string folderPath)
    {
        try
        {
            if (Directory.Exists(folderPath) && !Directory.EnumerateFileSystemEntries(folderPath).Any())
            {
                Directory.Delete(folderPath);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to clean up empty attachment directory {FolderPath}", folderPath);
        }
    }

    private static bool IsContractCodeUniqueViolation(DbUpdateException exception)
    {
        if (exception.InnerException is PostgresException postgresException)
        {
            return postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
                   (string.IsNullOrEmpty(postgresException.ConstraintName) ||
                    postgresException.ConstraintName.Contains("contract_code", StringComparison.OrdinalIgnoreCase));
        }

        var message = exception.InnerException?.Message ?? exception.Message;
        return message.Contains("ux_contracts_contract_code", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("23505", StringComparison.OrdinalIgnoreCase);
    }

    private static object CreateSnapshot(Contract contract, Customer customer) => new
    {
        contract.ContractCode,
        contract.ContractName,
        contract.CustomerId,
        customer.CustomerCode,
        CustomerName = customer.CompanyName,
        contract.EffectiveFrom,
        contract.EffectiveTo,
        contract.ContractValue,
        contract.Currency,
        contract.PaymentTerms,
        contract.ServiceTerms,
        contract.Status
    };

    private static ContractDetailResponse MapToDetailResponse(
        Contract contract,
        Customer customer,
        IReadOnlyList<ContractAttachment> attachments)
    {
        return new ContractDetailResponse
        {
            Id = contract.Id,
            ContractCode = contract.ContractCode,
            ContractName = contract.ContractName,
            CustomerId = contract.CustomerId,
            CustomerCode = customer.CustomerCode,
            CustomerName = customer.CompanyName,
            CustomerTaxCode = customer.TaxCode,
            CustomerLegalRepresentative = customer.LegalRepresentative,
            CustomerContactPerson = customer.ContactPerson,
            CustomerAddress = customer.Address,
            EffectiveFrom = contract.EffectiveFrom,
            EffectiveTo = contract.EffectiveTo,
            ContractValue = contract.ContractValue,
            Currency = contract.Currency,
            PaymentTerms = contract.PaymentTerms,
            ServiceTerms = contract.ServiceTerms,
            Status = contract.Status,
            CreatedBy = contract.CreatedBy,
            CreatedAt = contract.CreatedAt,
            UpdatedBy = contract.UpdatedBy,
            UpdatedAt = contract.UpdatedAt,
            Attachments = attachments.Select(x => new ContractAttachmentResponse
            {
                Id = x.Id,
                ContractId = x.ContractId,
                FileName = x.FileName,
                ContentType = x.ContentType,
                FileSize = x.FileSize,
                UploadedBy = x.UploadedBy,
                UploadedAt = x.UploadedAt
            }).ToList()
        };
    }

    private sealed record ActiveWorkflowSnapshot(
        int CurrentStepOrder,
        int TotalSteps,
        string? CurrentStepName,
        string? CurrentAssigneeName);
}
