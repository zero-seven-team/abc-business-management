namespace AbcBusinessManagement.Domain.Constants;

public static class RoleConstants
{
    public const string Sales = "Sales";
    public const string Operations = "Operations";
    public const string Accounting = "Accounting";
    public const string Legal = "Legal";
    public const string Management = "Management";
    public const string Admin = "Admin";

    public const string SalesOrAdmin = $"{Sales},{Admin}";
    public const string ManagementOrAdmin = $"{Management},{Admin}";
    public const string OperationsOrAdmin = $"{Operations},{Admin}";
    public const string OperationsAccountingOrAdmin = $"{Operations},{Accounting},{Admin}";
    public const string OperationsManagementOrAdmin = $"{Operations},{Management},{Admin}";

    public static readonly IReadOnlyList<string> All =
    [
        Sales,
        Operations,
        Accounting,
        Legal,
        Management,
        Admin
    ];

    public static bool IsValid(string? role) =>
        !string.IsNullOrWhiteSpace(role) &&
        All.Any(x => string.Equals(x, role.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string role) =>
        All.First(x => string.Equals(x, role.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string GetDefaultDepartment(string role) => role switch
    {
        Sales => "Phòng Kinh doanh",
        Operations => "Phòng Khai thác",
        Accounting => "Phòng Kế toán",
        Legal => "Phòng Pháp chế",
        Management => "Ban Giám đốc",
        Admin => "Quản trị hệ thống",
        _ => "Phòng ban khác"
    };
}
