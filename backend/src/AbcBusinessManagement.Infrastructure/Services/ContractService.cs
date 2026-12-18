using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.Contracts;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class ContractService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    IWorkflowEngineService workflowEngineService,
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

        var items = await contracts
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ContractSummaryResponse
            {
                Id = x.Id,
                ContractCode = x.ContractCode,
                ContractName = x.ContractName,
                CustomerId = x.CustomerId,
                CustomerCode = x.Customer.CustomerCode,
                CustomerName = x.Customer.CompanyName,
                EffectiveFrom = x.EffectiveFrom,
                EffectiveTo = x.EffectiveTo,
                ContractValue = x.ContractValue,
                Currency = x.Currency,
                Status = x.Status,
                AttachmentCount = x.Attachments.Count,
                CreatedBy = x.CreatedBy,
                CreatedAt = x.CreatedAt,
                UpdatedBy = x.UpdatedBy,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync(cancellationToken);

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
        var year = DateTime.UtcNow.Year;
        for (var attempt = 1; attempt <= AuditConstants.MaxContractCodeRetries; attempt++)
        {
            var nextCode = await GenerateNextContractCodeAsync(year, cancellationToken);
            var now = DateTime.UtcNow;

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
        contract.UpdatedAt = DateTime.UtcNow;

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

        // Quy tắc CTR-04: Chỉ cho phép nhân bản từ hợp đồng đã bị Từ chối (Rejected)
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
        var year = DateTime.UtcNow.Year;

        for (var attempt = 1; attempt <= AuditConstants.MaxContractCodeRetries; attempt++)
        {
            var nextCode = await GenerateNextContractCodeAsync(year, cancellationToken);
            var now = DateTime.UtcNow;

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

    private async Task<string> GenerateNextContractCodeAsync(int year, CancellationToken cancellationToken)
    {
        var prefix = $"HD-{year}-";
        var existingCodes = await dbContext.Contracts
            .AsNoTracking()
            .Where(x => x.ContractCode.StartsWith(prefix))
            .Select(x => x.ContractCode)
            .ToListAsync(cancellationToken);

        var maxSequence = 0;
        foreach (var code in existingCodes)
        {
            var suffix = code[prefix.Length..];
            if (int.TryParse(suffix, out var sequence) && sequence > maxSequence)
            {
                maxSequence = sequence;
            }
        }

        return $"{prefix}{maxSequence + 1:D3}";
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
}
