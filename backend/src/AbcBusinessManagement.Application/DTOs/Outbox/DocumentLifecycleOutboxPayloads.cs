namespace AbcBusinessManagement.Application.DTOs.Outbox;

public sealed class PriceListLifecycleOutboxPayload
{
    public Guid PriceListId { get; init; }
    public string PriceListCode { get; init; } = string.Empty;
    public string PriceListName { get; init; } = string.Empty;
    public Guid? RecipientUserId { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateOnly ValidFrom { get; init; }
    public DateOnly ValidTo { get; init; }
    public DateOnly EvaluatedDate { get; init; }
    public string PreviousStatus { get; init; } = string.Empty;
    public string NewStatus { get; init; } = string.Empty;
}

public sealed class DocumentExpiringSoonOutboxPayload
{
    public string DocumentTypeCode { get; init; } = string.Empty;
    public Guid DocumentId { get; init; }
    public string DocumentCode { get; init; } = string.Empty;
    public string DocumentTitle { get; init; } = string.Empty;
    public DateOnly ExpiryDate { get; init; }
    public DateOnly EvaluatedDate { get; init; }
    public int DaysRemaining { get; init; }
    public int ThresholdDays { get; init; }
    public string Severity { get; init; } = string.Empty;
    public Guid? PrimaryRecipientUserId { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
}
