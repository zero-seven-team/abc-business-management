namespace AbcBusinessManagement.Application.DTOs.Workflows;

public sealed class StepAssigneeOverrideInput
{
    public int StepOrder { get; init; }
    public Guid AssigneeUserId { get; init; }
}

public sealed class SubmitContractRequest
{
    public string? Note { get; init; }
    public List<StepAssigneeOverrideInput>? StepAssignees { get; init; }
}

public sealed class SubmitDocumentWorkflowInput
{
    public string DocumentTypeCode { get; init; } = string.Empty;
    public Guid DocumentId { get; init; }
    public string? IdempotencyKey { get; init; }
    public string? Note { get; init; }
    public IReadOnlyList<StepAssigneeOverrideInput>? StepAssignees { get; init; }
}

public sealed class WorkflowStepInstanceResponse
{
    public Guid Id { get; init; }
    public int StepOrder { get; init; }
    public string StepName { get; init; } = string.Empty;
    public string RequiredRole { get; init; } = string.Empty;
    public Guid AssigneeUserId { get; init; }
    public string AssigneeName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Decision { get; init; }
    public string? Comment { get; init; }
    public Guid? ActedByUserId { get; init; }
    public string? ActedByName { get; init; }
    public DateTime? ActedAt { get; init; }
    public int Version { get; init; }
    public bool CanCurrentUserAct { get; init; }
}

public sealed class WorkflowInstanceResponse
{
    public Guid Id { get; init; }
    public string DocumentTypeCode { get; init; } = string.Empty;
    public Guid DocumentId { get; init; }
    public string DocumentCode { get; init; } = string.Empty;
    public string DocumentTitle { get; init; } = string.Empty;
    public Guid WorkflowDefinitionId { get; init; }
    public int WorkflowDefinitionVersion { get; init; }
    public string Status { get; init; } = string.Empty;
    public int CurrentStepOrder { get; init; }
    public Guid SubmittedByUserId { get; init; }
    public string SubmittedByName { get; init; } = string.Empty;
    public DateTime SubmittedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public int Version { get; init; }
    public IReadOnlyList<WorkflowStepInstanceResponse> Steps { get; init; } = [];
}

public sealed class SubmitWorkflowResult
{
    public Guid DocumentId { get; init; }
    public string DocumentCode { get; init; } = string.Empty;
    public string DocumentStatus { get; init; } = string.Empty;
    public bool IsIdempotentReplay { get; init; }
    public WorkflowInstanceResponse WorkflowInstance { get; init; } = null!;
}

public sealed class SubmitContractResponse
{
    public Guid ContractId { get; init; }
    public string ContractCode { get; init; } = string.Empty;
    public string ContractStatus { get; init; } = string.Empty;
    public bool IsIdempotentReplay { get; init; }
    public WorkflowInstanceResponse WorkflowInstance { get; init; } = null!;
}

public sealed class PendingApprovalQueryRequest
{
    public string? DocumentTypeCode { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class PendingApprovalItemResponse
{
    public Guid WorkflowInstanceId { get; init; }
    public Guid StepInstanceId { get; init; }
    public int StepOrder { get; init; }
    public int TotalSteps { get; init; }
    public string StepName { get; init; } = string.Empty;
    public string RequiredRole { get; init; } = string.Empty;
    public string DocumentTypeCode { get; init; } = string.Empty;
    public Guid DocumentId { get; init; }
    public string DocumentCode { get; init; } = string.Empty;
    public string DocumentTitle { get; init; } = string.Empty;
    public string? CustomerName { get; init; }
    public decimal? ContractValue { get; init; }
    public string? ValueSummaryLabel { get; init; }
    public string SubmittedByName { get; init; } = string.Empty;
    public DateTime SubmittedAt { get; init; }
    public int InstanceVersion { get; init; }
    public int StepVersion { get; init; }
}

public sealed class ApprovalDecisionRequest
{
    public string? Comment { get; init; }
    public int? ExpectedVersion { get; init; }
}

public sealed class ApprovalActionResultResponse
{
    public string DocumentStatus { get; init; } = string.Empty;
    public WorkflowInstanceResponse WorkflowInstance { get; init; } = null!;
}
