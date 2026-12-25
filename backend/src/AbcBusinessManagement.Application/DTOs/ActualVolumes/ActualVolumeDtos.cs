namespace AbcBusinessManagement.Application.DTOs.ActualVolumes;

public sealed class ActualVolumeItemInput
{
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public string ServiceCategory { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public DateOnly? OperationDate { get; init; }
    public string? ReferenceNo { get; init; }
    public string? Notes { get; init; }
    public Guid? PriceListItemId { get; init; }
}

public sealed class CreateActualVolumeRequest
{
    public Guid ContractId { get; init; }
    public string BillingPeriod { get; init; } = string.Empty;
    public DateOnly PeriodFrom { get; init; }
    public DateOnly PeriodTo { get; init; }
    public string? Notes { get; init; }
    public List<ActualVolumeItemInput> Items { get; init; } = [];
}

public sealed class UpdateActualVolumeRequest
{
    public DateOnly PeriodFrom { get; init; }
    public DateOnly PeriodTo { get; init; }
    public string? Notes { get; init; }
    public int? ExpectedRowVersion { get; init; }
    public List<ActualVolumeItemInput> Items { get; init; } = [];
}

public sealed class ActualVolumeTransitionRequest
{
    public string? Note { get; init; }
    public int? ExpectedRowVersion { get; init; }
}

public sealed class ReopenActualVolumeDraftRequest
{
    public string Reason { get; init; } = string.Empty;
    public int? ExpectedRowVersion { get; init; }
}

public sealed class UnlockActualVolumeRequest
{
    public string Reason { get; init; } = string.Empty;
    public int? ExpectedRowVersion { get; init; }
}

public sealed class ActualVolumeQueryRequest
{
    public string? Search { get; init; }
    public Guid? CustomerId { get; init; }
    public Guid? ContractId { get; init; }
    public string? BillingPeriod { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class ActualVolumeItemResponse
{
    public Guid Id { get; init; }
    public string ServiceCode { get; init; } = string.Empty;
    public string ServiceName { get; init; } = string.Empty;
    public string ServiceCategory { get; init; } = string.Empty;
    public string ServiceCategoryName { get; init; } = string.Empty;
    public string UnitOfMeasure { get; init; } = string.Empty;
    public string UnitDisplayName { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
    public DateOnly? OperationDate { get; init; }
    public string? ReferenceNo { get; init; }
    public string? Notes { get; init; }
    public Guid? PriceListItemId { get; init; }
    public int SortOrder { get; init; }
}

public sealed class ActualVolumeSummaryResponse
{
    public Guid Id { get; init; }
    public string VolumeCode { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public Guid ContractId { get; init; }
    public string ContractCode { get; init; } = string.Empty;
    public string ContractName { get; init; } = string.Empty;
    public string BillingPeriod { get; init; } = string.Empty;
    public DateOnly PeriodFrom { get; init; }
    public DateOnly PeriodTo { get; init; }
    public string Status { get; init; } = string.Empty;
    public bool IsBilled { get; init; }
    public int ItemCount { get; init; }
    public string TotalQuantitySummary { get; init; } = string.Empty;
    public int UnlockCount { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}

public sealed class ActualVolumeDetailResponse
{
    public Guid Id { get; init; }
    public string VolumeCode { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public Guid ContractId { get; init; }
    public string ContractCode { get; init; } = string.Empty;
    public string ContractName { get; init; } = string.Empty;
    public string ContractStatus { get; init; } = string.Empty;
    public string BillingPeriod { get; init; } = string.Empty;
    public DateOnly PeriodFrom { get; init; }
    public DateOnly PeriodTo { get; init; }
    public string Status { get; init; } = string.Empty;
    public bool IsBilled { get; init; }
    public string? Notes { get; init; }
    public string? ReconciledBy { get; init; }
    public DateTime? ReconciledAt { get; init; }
    public string? LockedBy { get; init; }
    public DateTime? LockedAt { get; init; }
    public string? UnlockedBy { get; init; }
    public DateTime? UnlockedAt { get; init; }
    public string? UnlockReason { get; init; }
    public int UnlockCount { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public string? UpdatedBy { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public int RowVersion { get; init; }
    public bool CanEdit { get; init; }
    public bool CanDelete { get; init; }
    public bool CanReconcile { get; init; }
    public bool CanReopenDraft { get; init; }
    public bool CanLock { get; init; }
    public bool CanUnlock { get; init; }
    public IReadOnlyList<ActualVolumeItemResponse> Items { get; init; } = [];
}

public sealed class ActualVolumeUnlockedOutboxPayload
{
    public Guid ActualVolumeRecordId { get; init; }
    public string VolumeCode { get; init; } = string.Empty;
    public string ContractCode { get; init; } = string.Empty;
    public string BillingPeriod { get; init; } = string.Empty;
    public Guid? RecipientUserId { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public string UnlockedByName { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public int UnlockCount { get; init; }
}
