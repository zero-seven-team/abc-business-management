using AbcBusinessManagement.Application.Customers;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Customers;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class CustomerService(
    ApplicationDbContext dbContext,
    IAuditLogService auditLogService,
    IDateTimeProvider dateTimeProvider) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerResponse>> GetCustomersAsync(
        bool activeOnly = true,
        string? search = null,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim();
            query = query.Where(x => EF.Functions.ILike(x.Status, normalizedStatus));
        }
        else if (activeOnly)
        {
            query = query.Where(x => x.Status == AuditConstants.ActiveCustomerStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.CustomerCode, pattern) ||
                EF.Functions.ILike(x.CompanyName, pattern) ||
                EF.Functions.ILike(x.TaxCode, pattern) ||
                EF.Functions.ILike(x.LegalRepresentative, pattern) ||
                EF.Functions.ILike(x.ContactPerson, pattern));
        }

        return await query
            .OrderBy(x => x.CustomerCode)
            .Select(x => new CustomerResponse
            {
                Id = x.Id,
                CustomerCode = x.CustomerCode,
                CompanyName = x.CompanyName,
                TaxCode = x.TaxCode,
                LegalRepresentative = x.LegalRepresentative,
                ContactPerson = x.ContactPerson,
                ContactEmail = x.ContactEmail,
                ContactPhone = x.ContactPhone,
                Address = x.Address,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<CustomerResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var customer = await dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (customer is null)
        {
            throw new DomainException(
                "CUSTOMER_NOT_FOUND",
                $"Không tìm thấy khách hàng với mã định danh '{id}'.");
        }

        return MapCustomer(customer);
    }

    public async Task<CustomerOverviewResponse> GetOverviewAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var customer = await dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (customer is null)
        {
            throw new DomainException(
                "CUSTOMER_NOT_FOUND",
                $"Không tìm thấy khách hàng với mã định danh '{id}'.");
        }

        var todayVn = dateTimeProvider.TodayVietnam;
        var expiringBoundary = todayVn.AddDays(30);

        var contracts = await dbContext.Contracts
            .AsNoTracking()
            .Where(c => c.CustomerId == id)
            .Select(c => new { c.Status, c.EffectiveTo, c.ContractValue })
            .ToListAsync(cancellationToken);

        var priceListStatuses = await dbContext.PriceLists
            .AsNoTracking()
            .Where(p => p.CustomerId == id)
            .Select(p => p.Status)
            .ToListAsync(cancellationToken);

        var volumeStatuses = await dbContext.ActualVolumeRecords
            .AsNoTracking()
            .Where(v => v.CustomerId == id)
            .Select(v => v.Status)
            .ToListAsync(cancellationToken);

        var activeContracts = contracts
            .Where(c => string.Equals(c.Status, ContractStatusConstants.Active, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return new CustomerOverviewResponse
        {
            Customer = MapCustomer(customer),
            Metrics = new CustomerOverviewMetrics
            {
                TotalContracts = contracts.Count,
                ActiveContracts = activeContracts.Count,
                ExpiringSoonContracts = activeContracts.Count(c => c.EffectiveTo >= todayVn && c.EffectiveTo <= expiringBoundary),
                TotalActiveContractValue = activeContracts.Sum(c => c.ContractValue),
                TotalPriceLists = priceListStatuses.Count,
                EffectivePriceLists = priceListStatuses.Count(s => string.Equals(s, PriceListStatusConstants.Effective, StringComparison.OrdinalIgnoreCase)),
                TotalActualVolumeRecords = volumeStatuses.Count,
                LockedVolumeRecords = volumeStatuses.Count(s => string.Equals(s, ActualVolumeStatusConstants.Locked, StringComparison.OrdinalIgnoreCase))
            }
        };
    }

    public async Task<CustomerResponse> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var validated = CustomerValidator.Validate(request);

        var codeExists = await dbContext.Customers
            .AsNoTracking()
            .AnyAsync(x => x.CustomerCode.ToUpper() == validated.CustomerCode, cancellationToken);

        if (codeExists)
        {
            throw new DomainException(
                "CUSTOMER_CODE_EXISTS",
                $"Mã khách hàng '{validated.CustomerCode}' đã tồn tại trong hệ thống.");
        }

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            CustomerCode = validated.CustomerCode,
            CompanyName = validated.CompanyName,
            TaxCode = validated.TaxCode,
            LegalRepresentative = validated.LegalRepresentative,
            ContactPerson = validated.ContactPerson,
            ContactEmail = validated.ContactEmail,
            ContactPhone = validated.ContactPhone,
            Address = validated.Address,
            Status = AuditConstants.ActiveCustomerStatus,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        dbContext.Customers.Add(customer);
        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.Customer,
            EntityId = customer.Id,
            EntityCode = customer.CustomerCode,
            Action = AuditActionConstants.Actions.Create,
            PreviousStatus = null,
            NewStatus = customer.Status,
            NewValues = CreateSnapshot(customer),
            Note = $"Tạo mới khách hàng {customer.CustomerCode} - {customer.CompanyName}."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new DomainException(
                "CUSTOMER_CODE_EXISTS",
                $"Mã khách hàng '{validated.CustomerCode}' đã tồn tại trong hệ thống.");
        }

        return MapCustomer(customer);
    }

    public async Task<CustomerResponse> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var validated = CustomerValidator.Validate(request);

        var customer = await dbContext.Customers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (customer is null)
        {
            throw new DomainException(
                "CUSTOMER_NOT_FOUND",
                $"Không tìm thấy khách hàng với mã định danh '{id}'.");
        }

        var duplicateCode = await dbContext.Customers
            .AsNoTracking()
            .AnyAsync(x => x.Id != id && x.CustomerCode.ToUpper() == validated.CustomerCode, cancellationToken);

        if (duplicateCode)
        {
            throw new DomainException(
                "CUSTOMER_CODE_EXISTS",
                $"Mã khách hàng '{validated.CustomerCode}' đã được sử dụng bởi khách hàng khác.");
        }

        var oldSnapshot = CreateSnapshot(customer);

        customer.CustomerCode = validated.CustomerCode;
        customer.CompanyName = validated.CompanyName;
        customer.TaxCode = validated.TaxCode;
        customer.LegalRepresentative = validated.LegalRepresentative;
        customer.ContactPerson = validated.ContactPerson;
        customer.ContactEmail = validated.ContactEmail;
        customer.ContactPhone = validated.ContactPhone;
        customer.Address = validated.Address;
        customer.UpdatedAt = DateTime.UtcNow;

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.Customer,
            EntityId = customer.Id,
            EntityCode = customer.CustomerCode,
            Action = AuditActionConstants.Actions.Update,
            PreviousStatus = customer.Status,
            NewStatus = customer.Status,
            OldValues = oldSnapshot,
            NewValues = CreateSnapshot(customer),
            Note = string.IsNullOrWhiteSpace(request.Note)
                ? $"Cập nhật thông tin khách hàng {customer.CustomerCode}."
                : request.Note.Trim()
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new DomainException(
                "CUSTOMER_CODE_EXISTS",
                $"Mã khách hàng '{validated.CustomerCode}' đã tồn tại trong hệ thống.");
        }

        return MapCustomer(customer);
    }

    public async Task<CustomerResponse> UpdateStatusAsync(
        Guid id,
        UpdateCustomerStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var newStatus = CustomerValidator.ValidateStatus(request);

        var customer = await dbContext.Customers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (customer is null)
        {
            throw new DomainException(
                "CUSTOMER_NOT_FOUND",
                $"Không tìm thấy khách hàng với mã định danh '{id}'.");
        }

        var previousStatus = customer.Status;
        var oldSnapshot = CreateSnapshot(customer);

        customer.Status = newStatus;
        customer.UpdatedAt = DateTime.UtcNow;

        var defaultNote = newStatus == AuditConstants.ActiveCustomerStatus
            ? $"Kích hoạt lại khách hàng {customer.CustomerCode}."
            : $"Tạm ngưng khách hàng {customer.CustomerCode}.";

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.Customer,
            EntityId = customer.Id,
            EntityCode = customer.CustomerCode,
            Action = AuditActionConstants.Actions.StatusChange,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            OldValues = oldSnapshot,
            NewValues = CreateSnapshot(customer),
            Note = string.IsNullOrWhiteSpace(request.Note) ? defaultNote : request.Note.Trim()
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return MapCustomer(customer);
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation;

    private static object CreateSnapshot(Customer customer) => new
    {
        customer.CustomerCode,
        customer.CompanyName,
        customer.TaxCode,
        customer.LegalRepresentative,
        customer.ContactPerson,
        customer.ContactEmail,
        customer.ContactPhone,
        customer.Address,
        customer.Status
    };

    private static CustomerResponse MapCustomer(Customer customer) => new()
    {
        Id = customer.Id,
        CustomerCode = customer.CustomerCode,
        CompanyName = customer.CompanyName,
        TaxCode = customer.TaxCode,
        LegalRepresentative = customer.LegalRepresentative,
        ContactPerson = customer.ContactPerson,
        ContactEmail = customer.ContactEmail,
        ContactPhone = customer.ContactPhone,
        Address = customer.Address,
        Status = customer.Status,
        CreatedAt = customer.CreatedAt,
        UpdatedAt = customer.UpdatedAt
    };
}
