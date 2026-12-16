using AbcBusinessManagement.Application.DTOs.Workflows;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IWorkflowDefinitionService
{
    Task<IReadOnlyList<WorkflowDefinitionResponse>> GetAllAsync(
        string? documentTypeCode = null,
        bool activeOnly = false,
        CancellationToken cancellationToken = default);

    Task<WorkflowDefinitionResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkflowAssigneeOptionResponse>> GetEligibleAssigneesAsync(
        string? role = null,
        CancellationToken cancellationToken = default);

    Task<WorkflowDefinitionResponse> CreateAsync(
        CreateWorkflowDefinitionRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkflowDefinitionResponse> UpdateAsync(
        Guid id,
        UpdateWorkflowDefinitionRequest request,
        CancellationToken cancellationToken = default);

    Task<WorkflowDefinitionResponse> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
