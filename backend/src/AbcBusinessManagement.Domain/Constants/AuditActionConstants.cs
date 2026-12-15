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
    }

    public static class Actions
    {
        public const string Create = "CREATE";
        public const string Update = "UPDATE";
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
    }
}
