namespace AbcBusinessManagement.Application.DTOs.Customers;

public sealed class CustomerOverviewResponse
{
    public CustomerResponse Customer { get; init; } = new();
    public CustomerOverviewMetrics Metrics { get; init; } = new();
}

public sealed class CustomerOverviewMetrics
{
    public int TotalContracts { get; init; }
    public int ActiveContracts { get; init; }
    public int ExpiringSoonContracts { get; init; }
    public decimal TotalActiveContractValue { get; init; }
    public int TotalPriceLists { get; init; }
    public int EffectivePriceLists { get; init; }
    public int TotalActualVolumeRecords { get; init; }
    public int LockedVolumeRecords { get; init; }
}
