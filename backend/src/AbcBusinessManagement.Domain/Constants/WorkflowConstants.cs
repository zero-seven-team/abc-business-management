namespace AbcBusinessManagement.Domain.Constants;

public static class DocumentTypeCodes
{
    public const string Contract = "CONTRACT";
    public const string Addendum = "ADDENDUM";
    public const string PriceList = "PRICE_LIST";
    public const string PaymentStatement = "PAYMENT_STATEMENT";
}

public static class WorkflowInstanceStatuses
{
    public const string InProgress = "InProgress";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string RevisionRequested = "RevisionRequested";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All =
    [
        InProgress,
        Approved,
        Rejected,
        RevisionRequested,
        Cancelled
    ];
}

public static class WorkflowStepStatuses
{
    public const string Pending = "Pending";
    public const string InProgress = "InProgress";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string RevisionRequested = "RevisionRequested";
    public const string Skipped = "Skipped";

    public static readonly IReadOnlyList<string> All =
    [
        Pending,
        InProgress,
        Approved,
        Rejected,
        RevisionRequested,
        Skipped
    ];
}

public static class WorkflowDecisions
{
    public const string Approve = "Approve";
    public const string Reject = "Reject";
    public const string RequestRevision = "RequestRevision";
}
