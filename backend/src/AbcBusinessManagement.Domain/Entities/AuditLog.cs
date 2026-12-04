namespace AbcBusinessManagement.Domain.Entities;

/// <summary>
/// Bản ghi nhật ký truy vết độc lập theo mô hình append-only (chỉ thêm mới, không chỉnh sửa hoặc xóa).
/// </summary>
public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string EntityCode { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public Guid? ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string ActorRole { get; set; } = string.Empty;
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? Note { get; set; }
    public string? TraceId { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
