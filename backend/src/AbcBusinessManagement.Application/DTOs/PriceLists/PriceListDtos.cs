using AbcBusinessManagement.Application.DTOs.Workflows;

namespace AbcBusinessManagement.Application.DTOs.PriceLists;

public sealed class PriceListItemInput
{
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public decimal VatRate { get; init; } = 8m;
    public string? Description { get; init; }
}

public sealed class CreatePriceListRequest
{
    public string Name { get; init; } = string.Empty;
    public string ScopeType { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public Guid? ContractId { get; init; }
    public string ServiceCategory { get; init; } = string.Empty;
    public DateOnly ValidFrom { get; init; }
    public DateOnly ValidTo { get; init; }
    public string? Notes { get; init; }
    public List<PriceListItemInput> Items { get; init; } = [];
}

public sealed class UpdatePriceListRequest
{
    public string Name { get; init; } = string.Empty;
    public string ScopeType { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public Guid? ContractId { get; init; }
    public string ServiceCategory { get; init; } = string.Empty;
    public DateOnly ValidFrom { get; init; }
    public DateOnly ValidTo { get; init; }
    public string? Notes { get; init; }
    public int? ExpectedRowVersion { get; init; }
    public List<PriceListItemInput> Items { get; init; } = [];
}

public sealed class CreatePriceListVersionRequest
{
    public string? Name { get; init; }
    public DateOnly? ValidFrom { get; init; }
    public DateOnly? ValidTo { get; init; }
    public string? Notes { get; init; }
}

public sealed class SubmitPriceListRequest
{
    public string? Note { get; init; }
    public List<StepAssigneeOverrideInput>? StepAssignees { get; init; }
}

public sealed class SubmitPriceListResponse
{
    public Guid PriceListId { get; init; }
    public string PriceListCode { get; init; } = string.Empty;
    public string PriceListStatus { get; init; } = string.Empty;
    public bool IsIdempotentReplay { get; init; }
    public WorkflowInstanceResponse WorkflowInstance { get; init; } = null!;
}

public sealed class PriceListQueryRequest
{
    public string? Search { get; init; }
    public Guid? CustomerId { get; init; }
    public Guid? ContractId { get; init; }
    public string? ScopeType { get; init; }
    public string? ServiceCategory { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? SortBy { get; init; }
    public string? SortDir { get; init; }
}

public sealed class PriceListItemResponse
{
    public Guid Id { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;
    public string UnitDisplayName { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public decimal VatRate { get; init; }
    public string? Description { get; init; }
    public int SortOrder { get; init; }
}

public sealed class PriceListVersionSummaryResponse
{
    public Guid Id { get; init; }
    public string PriceListCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int VersionNumber { get; init; }
    public DateOnly ValidFrom { get; init; }
    public DateOnly ValidTo { get; init; }
    public string Status { get; init; } = string.Empty;
    public bool IsReferencedByBilling { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? EffectiveAt { get; init; }
    public DateTime? SupersededAt { get; init; }
}

public sealed class PriceListSummaryResponse
{
    public Guid Id { get; init; }
    public string PriceListCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ScopeType { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public Guid? ContractId { get; init; }
    public string? ContractCode { get; init; }
    public string ServiceCategory { get; init; } = string.Empty;
    public string ServiceCategoryName { get; init; } = string.Empty;
    public int VersionNumber { get; init; }
    public DateOnly ValidFrom { get; init; }
    public DateOnly ValidTo { get; init; }
    public string Currency { get; init; } = "VND";
    public string Status { get; init; } = string.Empty;
    public int ItemCount { get; init; }
    public bool IsReferencedByBilling { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public int? CurrentStepOrder { get; init; }
    public int? TotalSteps { get; init; }
    public string? CurrentStepName { get; init; }
    public string? CurrentAssigneeName { get; init; }
}

public sealed class PriceListDetailResponse
{
    public Guid Id { get; init; }
    public string PriceListCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string ScopeType { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public Guid? ContractId { get; init; }
    public string? ContractCode { get; init; }
    public string? ContractName { get; init; }
    public string ServiceCategory { get; init; } = string.Empty;
    public string ServiceCategoryName { get; init; } = string.Empty;
    public int VersionNumber { get; init; }
    public Guid? ParentPriceListId { get; init; }
    public Guid RootPriceListId { get; init; }
    public Guid? AppliedAddendumId { get; init; }
    public DateOnly ValidFrom { get; init; }
    public DateOnly ValidTo { get; init; }
    public string Currency { get; init; } = "VND";
    public string Status { get; init; } = string.Empty;
    public bool IsReferencedByBilling { get; init; }
    public string? Notes { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public string? UpdatedBy { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public DateTime? ApprovedAt { get; init; }
    public DateTime? EffectiveAt { get; init; }
    public DateTime? SupersededAt { get; init; }
    public int RowVersion { get; init; }
    public bool CanEdit { get; init; }
    public bool CanDelete { get; init; }
    public bool CanSubmit { get; init; }
    public bool CanCreateNewVersion { get; init; }
    public IReadOnlyList<PriceListItemResponse> Items { get; init; } = [];
    public IReadOnlyList<PriceListVersionSummaryResponse> Versions { get; init; } = [];
}

public sealed class ServiceCatalogOptionResponse
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}

public sealed class StandardServiceTemplateResponse
{
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public string ServiceCategory { get; init; } = string.Empty;
    public string ServiceCategoryName { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;
    public string UnitDisplayName { get; init; } = string.Empty;
    public decimal DefaultVatRate { get; init; }
}

public sealed class ServiceCatalogResponse
{
    public IReadOnlyList<ServiceCatalogOptionResponse> ServiceCategories { get; init; } = [];
    public IReadOnlyList<ServiceCatalogOptionResponse> UnitsOfMeasure { get; init; } = [];
    public IReadOnlyList<StandardServiceTemplateResponse> StandardServices { get; init; } = [];
}
