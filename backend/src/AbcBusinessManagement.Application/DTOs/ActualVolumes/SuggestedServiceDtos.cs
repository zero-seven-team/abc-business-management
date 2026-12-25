namespace AbcBusinessManagement.Application.DTOs.ActualVolumes;

public sealed class ContractSuggestedServicesResponse
{
    public Guid ContractId { get; init; }
    public string ContractCode { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public DateOnly AsOfDate { get; init; }
    public bool HasEffectivePriceList { get; init; }
    public IReadOnlyList<SuggestedServiceItemResponse> Items { get; init; } = [];
}

public sealed class SuggestedServiceItemResponse
{
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public string ServiceCategory { get; init; } = string.Empty;
    public string ServiceCategoryName { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;
    public string UnitDisplayName { get; init; } = string.Empty;
    public decimal? UnitPrice { get; init; }
    public decimal VatRate { get; init; }
    public Guid? PriceListId { get; init; }
    public string? PriceListCode { get; init; }
    public Guid? PriceListItemId { get; init; }
    public string Source { get; init; } = string.Empty;
    public string SourceLabel { get; init; } = string.Empty;
}
