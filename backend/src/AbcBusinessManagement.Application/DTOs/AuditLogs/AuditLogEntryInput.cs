namespace AbcBusinessManagement.Application.DTOs.AuditLogs;

public sealed class AuditLogEntryInput
{
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public string EntityCode { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public Guid? ActorId { get; init; }
    public string? ActorName { get; init; }
    public string? ActorRole { get; init; }
    public string? PreviousStatus { get; init; }
    public string? NewStatus { get; init; }
    public object? OldValues { get; init; }
    public object? NewValues { get; init; }
    public string? Note { get; init; }
}
