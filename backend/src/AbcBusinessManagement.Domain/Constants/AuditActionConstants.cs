namespace AbcBusinessManagement.Domain.Constants;

public static class AuditActionConstants
{
    public static class EntityTypes
    {
        public const string Contract = "Contract";
        public const string Customer = "Customer";
        public const string User = "User";
        public const string Auth = "Auth";
        public const string DocumentType = "DocumentType";
        public const string WorkflowDefinition = "WorkflowDefinition";
        public const string WorkflowInstance = "WorkflowInstance";
        public const string OutboxEvent = "OutboxEvent";
        public const string Notification = "Notification";
        public const string PriceList = "PriceList";
        public const string ActualVolume = "ActualVolume";
    }

    public static class Actions
    {
        public const string Create = "CREATE";
        public const string Update = "UPDATE";
        public const string Delete = "DELETE";
        public const string Activate = "ACTIVATE";
        public const string UploadAttachment = "UPLOAD_ATTACHMENT";
        public const string DeleteAttachment = "DELETE_ATTACHMENT";
        public const string StatusChange = "STATUS_CHANGE";
        public const string Login = "LOGIN";
        public const string Submit = "SUBMIT";
        public const string Clone = "CLONE";
        public const string ApproveStep = "APPROVE_STEP";
        public const string Approve = "APPROVE";
        public const string Reject = "REJECT";
        public const string RequestRevision = "REQUEST_REVISION";
        public const string AutoActivate = "AUTO_ACTIVATE";
        public const string AutoExpire = "AUTO_EXPIRE";
        public const string RetryOutbox = "RETRY_OUTBOX";
        public const string CreateVersion = "CREATE_VERSION";
        public const string Supersede = "SUPERSEDE";
        public const string Reconcile = "RECONCILE";
        public const string ReopenDraft = "REOPEN_DRAFT";
        public const string LockPeriod = "LOCK_PERIOD";
        public const string UnlockPeriod = "UNLOCK_PERIOD";
    }

    public static class SystemActors
    {
        public const string BackgroundJobName = "SYSTEM | Tác vụ tự động";
        public const string BackgroundJobRole = "System";
    }
}
