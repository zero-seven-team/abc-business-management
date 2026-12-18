using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.Domain.Entities;

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RecipientUserId { get; set; }
    public Guid? OutboxEventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Severity { get; set; } = NotificationSeverities.Info;
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public string? EntityCode { get; set; }
    public string? ActionUrl { get; set; }
    public string DedupKey { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? RecipientUser { get; set; }
    public OutboxEvent? OutboxEvent { get; set; }
}
