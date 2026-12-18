namespace AbcBusinessManagement.Domain.Constants;

public static class NotificationSeverities
{
    public const string Info = "Info";
    public const string Success = "Success";
    public const string Warning = "Warning";
    public const string Danger = "Danger";

    public static readonly IReadOnlyList<string> All =
    [
        Info,
        Success,
        Warning,
        Danger
    ];
}
