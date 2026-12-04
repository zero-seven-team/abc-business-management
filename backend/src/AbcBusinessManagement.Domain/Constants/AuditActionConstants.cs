namespace AbcBusinessManagement.Domain.Constants;

public static class AuditActionConstants
{
    public static class EntityTypes
    {
        public const string Contract = "Contract";
        public const string Customer = "Customer";
        public const string User = "User";
        public const string Auth = "Auth";
    }

    public static class Actions
    {
        public const string Create = "CREATE";
        public const string Update = "UPDATE";
        public const string UploadAttachment = "UPLOAD_ATTACHMENT";
        public const string DeleteAttachment = "DELETE_ATTACHMENT";
        public const string StatusChange = "STATUS_CHANGE";
        public const string Login = "LOGIN";
    }
}
