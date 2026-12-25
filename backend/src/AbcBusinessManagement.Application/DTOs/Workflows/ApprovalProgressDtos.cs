namespace AbcBusinessManagement.Application.DTOs.Workflows;

public sealed class DocumentApprovalProgressResponse
{
    public string DocumentTypeCode { get; init; } = string.Empty;
    public Guid DocumentId { get; init; }
    public string DocumentCode { get; init; } = string.Empty;
    public string DocumentTitle { get; init; } = string.Empty;
    public string DocumentStatus { get; init; } = string.Empty;
    public bool HasWorkflow { get; init; }
    public int TotalRounds { get; init; }
    public ApprovalRoundSummaryResponse? ActiveRound { get; init; }
    public IReadOnlyList<ApprovalProgressStepResponse> CompletedSteps { get; init; } = [];
    public ApprovalProgressStepResponse? CurrentStep { get; init; }
    public IReadOnlyList<ApprovalProgressStepResponse> RemainingSteps { get; init; } = [];
    public IReadOnlyList<ApprovalRoundDetailResponse> Rounds { get; init; } = [];
}

public sealed class ApprovalRoundSummaryResponse
{
    public int RoundNumber { get; init; }
    public Guid WorkflowInstanceId { get; init; }
    public int WorkflowDefinitionVersion { get; init; }
    public int InstanceVersion { get; init; }
    public string Status { get; init; } = string.Empty;
    public int CurrentStepOrder { get; init; }
    public int TotalSteps { get; init; }
    public string SubmittedByName { get; init; } = string.Empty;
    public DateTime SubmittedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
}

public sealed class ApprovalRoundDetailResponse
{
    public int RoundNumber { get; init; }
    public Guid WorkflowInstanceId { get; init; }
    public int WorkflowDefinitionVersion { get; init; }
    public int InstanceVersion { get; init; }
    public string Status { get; init; } = string.Empty;
    public int CurrentStepOrder { get; init; }
    public int TotalSteps { get; init; }
    public string SubmittedByName { get; init; } = string.Empty;
    public DateTime SubmittedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public IReadOnlyList<ApprovalProgressStepResponse> Steps { get; init; } = [];
}

public sealed class ApprovalProgressStepResponse
{
    public Guid StepInstanceId { get; init; }
    public int StepOrder { get; init; }
    public string StepName { get; init; } = string.Empty;
    public string RequiredRole { get; init; } = string.Empty;
    public Guid AssigneeUserId { get; init; }
    public string AssigneeName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Decision { get; init; }
    public string? Comment { get; init; }
    public string? ActedByName { get; init; }
    public DateTime? ActedAt { get; init; }
    public bool CanCurrentUserAct { get; init; }
}

public sealed class ContractLifecycleRunResult
{
    public DateOnly EvaluatedDate { get; init; }
    public bool LockAcquired { get; init; }
    public int ActivatedCount { get; init; }
    public int ExpiredCount { get; init; }
    public IReadOnlyList<string> ActivatedContractCodes { get; init; } = [];
    public IReadOnlyList<string> ExpiredContractCodes { get; init; } = [];
    public DateTime ExecutedAtUtc { get; init; }
}
