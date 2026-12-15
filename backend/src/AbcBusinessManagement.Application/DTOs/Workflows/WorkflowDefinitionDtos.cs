namespace AbcBusinessManagement.Application.DTOs.Workflows;

public sealed class WorkflowStepDefinitionResponse
{
    public Guid Id { get; init; }
    public int StepOrder { get; init; }
    public string StepName { get; init; } = string.Empty;
    public string RequiredRole { get; init; } = string.Empty;
    public Guid? DefaultAssigneeUserId { get; init; }
    public string? DefaultAssigneeEmployeeCode { get; init; }
    public string? DefaultAssigneeName { get; init; }
    public bool AllowReassign { get; init; }
}

public sealed class WorkflowDefinitionResponse
{
    public Guid Id { get; init; }
    public Guid DocumentTypeId { get; init; }
    public string DocumentTypeCode { get; init; } = string.Empty;
    public string DocumentTypeName { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int Version { get; init; }
    public bool IsActive { get; init; }
    public string? Description { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public IReadOnlyList<WorkflowStepDefinitionResponse> Steps { get; init; } = [];
}

public sealed class WorkflowStepDefinitionInput
{
    public int StepOrder { get; init; }
    public string StepName { get; init; } = string.Empty;
    public string RequiredRole { get; init; } = string.Empty;
    public Guid? DefaultAssigneeUserId { get; init; }
    public bool AllowReassign { get; init; } = true;
}

public sealed class CreateWorkflowDefinitionRequest
{
    public Guid DocumentTypeId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool ActivateImmediately { get; init; } = true;
    public List<WorkflowStepDefinitionInput> Steps { get; init; } = [];
}

public sealed class UpdateWorkflowDefinitionRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public List<WorkflowStepDefinitionInput> Steps { get; init; } = [];
}
