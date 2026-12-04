using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;

namespace AbcBusinessManagement.Application.Interfaces;

/// <summary>
/// Dịch vụ ghi và tra cứu nhật ký truy vết theo nguyên tắc append-only (không sửa/xóa).
/// </summary>
public interface IAuditLogService
{
    /// <summary>
    /// Thêm bản ghi AuditLog vào DbContext hiện tại để lưu cùng giao dịch nghiệp vụ (SaveChangesAsync).
    /// </summary>
    void AddEntry(AuditLogEntryInput entry);

    /// <summary>
    /// Ghi nhận ngay một bản ghi AuditLog độc lập (ví dụ sự kiện đăng nhập).
    /// </summary>
    Task RecordStandaloneAsync(AuditLogEntryInput entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Tra cứu danh sách nhật ký có lọc và phân trang (chỉ đọc).
    /// </summary>
    Task<PagedResult<AuditLogResponse>> GetLogsAsync(
        AuditLogQueryRequest query,
        CancellationToken cancellationToken = default);
}
