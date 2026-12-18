namespace AbcBusinessManagement.Application.DTOs.Notifications;

public sealed class NotificationResponse
{
    public Guid Id { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public string? EntityType { get; init; }
    public Guid? EntityId { get; init; }
    public string? EntityCode { get; init; }
    public string? ActionUrl { get; init; }
    public bool IsRead { get; init; }
    public DateTime? ReadAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class NotificationQueryRequest
{
    public bool UnreadOnly { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class NotificationPagedResponse
{
    public IReadOnlyList<NotificationResponse> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalItems { get; init; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalItems / (double)PageSize);
    public int UnreadCount { get; init; }
}

public sealed class UnreadCountResponse
{
    public int UnreadCount { get; init; }
}

public sealed class MarkAllReadResponse
{
    public int MarkedCount { get; init; }
    public int UnreadCount { get; init; }
}

public sealed class NotificationDraft
{
    public Guid RecipientUserId { get; init; }
    public Guid? OutboxEventId { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public string? EntityType { get; init; }
    public Guid? EntityId { get; init; }
    public string? EntityCode { get; init; }
    public string? ActionUrl { get; init; }
    public string DedupKey { get; init; } = string.Empty;
}
