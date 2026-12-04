namespace AbcBusinessManagement.Application.DTOs.AuditLogs;

public sealed class AuditLogResponse
{
    public Guid Id { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public string EntityCode { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public Guid? ActorId { get; init; }
    public string ActorName { get; init; } = string.Empty;
    public string ActorRole { get; init; } = string.Empty;
    public string? PreviousStatus { get; init; }
    public string? NewStatus { get; init; }
    public string? OldValuesJson { get; init; }
    public string? NewValuesJson { get; init; }
    public string? Note { get; init; }
    public string? TraceId { get; init; }
    public DateTime OccurredAt { get; init; }
}
