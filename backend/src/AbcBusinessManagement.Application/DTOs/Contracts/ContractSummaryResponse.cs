namespace AbcBusinessManagement.Application.DTOs.Contracts;

public sealed class ContractSummaryResponse
{
    public Guid Id { get; init; }
    public string ContractCode { get; init; } = string.Empty;
    public string ContractName { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public string CustomerCode { get; init; } = string.Empty;
    public string CustomerName { get; init; } = string.Empty;
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly EffectiveTo { get; init; }
    public decimal ContractValue { get; init; }
    public string Currency { get; init; } = "VND";
    public string Status { get; init; } = "Draft";
    public int AttachmentCount { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public string? UpdatedBy { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public int? CurrentStepOrder { get; init; }
    public int? TotalSteps { get; init; }
    public string? CurrentStepName { get; init; }
    public string? CurrentAssigneeName { get; init; }
}
