namespace AbcBusinessManagement.Application.Interfaces;

public sealed class DocumentApprovalSnapshot
{
    public Guid DocumentId { get; init; }
    public string DocumentCode { get; init; } = string.Empty;
    public string DocumentTitle { get; init; } = string.Empty;
    public string CurrentStatus { get; init; } = string.Empty;
    public string AuditEntityType { get; init; } = string.Empty;
}

public sealed record DocumentStatusTransition(
    string PreviousStatus,
    string NewStatus,
    string AuditEntityType);

public sealed record PendingDocumentMetadata(
    string? CustomerName,
    decimal? DocumentValue,
    string? ValueSummaryLabel = null);

public sealed record DocumentProgressHeader(
    Guid DocumentId,
    string DocumentCode,
    string DocumentTitle,
    string DocumentStatus);

/// <summary>
/// Điểm mở rộng trừu tượng cho các loại hồ sơ đi qua Dynamic Workflow Engine
/// (Hợp đồng ở Sprint 03, Bảng giá Sprint 05, Bảng thanh toán Sprint 06, Phụ lục Sprint 08).
/// </summary>
public interface IDocumentApprovalHandler
{
    string DocumentTypeCode { get; }

    Task<string?> GetCurrentStatusAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task<DocumentProgressHeader?> GetProgressHeaderAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, PendingDocumentMetadata>> GetPendingMetadataAsync(
        IReadOnlyCollection<Guid> documentIds,
        CancellationToken cancellationToken = default);

    Task<DocumentApprovalSnapshot> ValidateForSubmitAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task<DocumentStatusTransition> OnWorkflowSubmittedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default);

    Task<DocumentStatusTransition> OnWorkflowStepApprovedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        int completedStepOrder,
        int nextStepOrder,
        CancellationToken cancellationToken = default);

    Task<DocumentStatusTransition> OnWorkflowApprovedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default);

    Task<DocumentStatusTransition> OnWorkflowRejectedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        string reason,
        CancellationToken cancellationToken = default);

    Task<DocumentStatusTransition> OnWorkflowRevisionRequestedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        string reason,
        CancellationToken cancellationToken = default);
}
