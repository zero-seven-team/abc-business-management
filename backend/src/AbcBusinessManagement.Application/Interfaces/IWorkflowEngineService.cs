using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.Workflows;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IWorkflowEngineService
{
    Task<SubmitWorkflowResult> SubmitDocumentAsync(
        SubmitDocumentWorkflowInput input,
        CancellationToken cancellationToken = default);

    Task<PagedResult<PendingApprovalItemResponse>> GetPendingApprovalsAsync(
        PendingApprovalQueryRequest query,
        CancellationToken cancellationToken = default);

    Task<WorkflowInstanceResponse> GetInstanceByIdAsync(
        Guid instanceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkflowInstanceResponse>> GetInstancesByDocumentAsync(
        string documentTypeCode,
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task<DocumentApprovalProgressResponse> GetDocumentProgressAsync(
        string documentTypeCode,
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task<ApprovalActionResultResponse> ApproveStepAsync(
        Guid instanceId,
        Guid stepInstanceId,
        ApprovalDecisionRequest request,
        CancellationToken cancellationToken = default);

    Task<ApprovalActionResultResponse> RejectStepAsync(
        Guid instanceId,
        Guid stepInstanceId,
        ApprovalDecisionRequest request,
        CancellationToken cancellationToken = default);

    Task<ApprovalActionResultResponse> RequestRevisionAsync(
        Guid instanceId,
        Guid stepInstanceId,
        ApprovalDecisionRequest request,
        CancellationToken cancellationToken = default);
}
