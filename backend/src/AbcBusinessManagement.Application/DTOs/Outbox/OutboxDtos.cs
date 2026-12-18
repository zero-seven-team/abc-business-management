namespace AbcBusinessManagement.Application.DTOs.Outbox;

public sealed class OutboxEventInput
{
    public string EventType { get; init; } = string.Empty;
    public string AggregateType { get; init; } = string.Empty;
    public Guid AggregateId { get; init; }
    public string IdempotencyKey { get; init; } = string.Empty;
    public object Payload { get; init; } = new();
    public int? MaxRetries { get; init; }
}

public sealed class OutboxEventResponse
{
    public Guid Id { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string AggregateType { get; init; } = string.Empty;
    public Guid AggregateId { get; init; }
    public string IdempotencyKey { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int RetryCount { get; init; }
    public int MaxRetries { get; init; }
    public DateTime NextAttemptAt { get; init; }
    public DateTime? LockedUntil { get; init; }
    public string? LastError { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ProcessedAt { get; init; }
}

public sealed class OutboxEventQueryRequest
{
    public string? Status { get; set; }
    public string? EventType { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class OutboxSummaryResponse
{
    public int PendingCount { get; init; }
    public int ProcessingCount { get; init; }
    public int ProcessedCount { get; init; }
    public int FailedCount { get; init; }
}

public sealed class OutboxEventPagedResponse
{
    public IReadOnlyList<OutboxEventResponse> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalItems { get; init; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);
    public OutboxSummaryResponse Summary { get; init; } = new();
}

public sealed class OutboxProcessBatchResult
{
    public int ClaimedCount { get; init; }
    public int ProcessedCount { get; init; }
    public int RetriedCount { get; init; }
    public int FailedCount { get; init; }
    public DateTime ExecutedAtUtc { get; init; }
}

public sealed class WorkflowOutboxPayload
{
    public Guid WorkflowInstanceId { get; init; }
    public Guid? StepInstanceId { get; init; }
    public string DocumentTypeCode { get; init; } = string.Empty;
    public Guid DocumentId { get; init; }
    public string DocumentCode { get; init; } = string.Empty;
    public string DocumentTitle { get; init; } = string.Empty;
    public int StepOrder { get; init; }
    public int TotalSteps { get; init; }
    public string StepName { get; init; } = string.Empty;
    public Guid SubmittedByUserId { get; init; }
    public string SubmittedByName { get; init; } = string.Empty;
    public Guid? ActedByUserId { get; init; }
    public string? ActedByName { get; init; }
    public Guid? NextAssigneeUserId { get; init; }
    public string? NextAssigneeName { get; init; }
    public int? NextStepOrder { get; init; }
    public string? NextStepName { get; init; }
    public string? Comment { get; init; }
}

public sealed class ContractLifecycleOutboxPayload
{
    public Guid ContractId { get; init; }
    public string ContractCode { get; init; } = string.Empty;
    public string ContractName { get; init; } = string.Empty;
    public Guid? RecipientUserId { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateOnly EffectiveFrom { get; init; }
    public DateOnly EffectiveTo { get; init; }
    public DateOnly EvaluatedDate { get; init; }
    public string PreviousStatus { get; init; } = string.Empty;
    public string NewStatus { get; init; } = string.Empty;
}
