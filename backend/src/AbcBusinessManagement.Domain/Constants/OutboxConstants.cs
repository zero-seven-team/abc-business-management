namespace AbcBusinessManagement.Domain.Constants;

public static class OutboxEventStatuses
{
    public const string Pending = "Pending";
    public const string Processing = "Processing";
    public const string Processed = "Processed";
    public const string Failed = "Failed";

    public static readonly IReadOnlyList<string> All =
    [
        Pending,
        Processing,
        Processed,
        Failed
    ];
}

public static class OutboxEventTypes
{
    public const string WorkflowSubmitted = "workflow.submitted";
    public const string WorkflowStepApproved = "workflow.step_approved";
    public const string WorkflowApproved = "workflow.approved";
    public const string WorkflowRejected = "workflow.rejected";
    public const string WorkflowRevisionRequested = "workflow.revision_requested";
    public const string ContractActivated = "contract.activated";
    public const string ContractExpired = "contract.expired";

    public static readonly IReadOnlyList<string> All =
    [
        WorkflowSubmitted,
        WorkflowStepApproved,
        WorkflowApproved,
        WorkflowRejected,
        WorkflowRevisionRequested,
        ContractActivated,
        ContractExpired
    ];
}

public static class OutboxAggregateTypes
{
    public const string WorkflowInstance = "WorkflowInstance";
    public const string Contract = "Contract";
}
