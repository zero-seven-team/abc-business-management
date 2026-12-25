namespace AbcBusinessManagement.Domain.Constants;

public static class PriceListScopeTypes
{
    public const string Contract = "Contract";
    public const string Customer = "Customer";

    public static readonly IReadOnlyList<string> All =
    [
        Contract,
        Customer
    ];

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        All.Any(x => string.Equals(x, value.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string value) =>
        All.First(x => string.Equals(x, value.Trim(), StringComparison.OrdinalIgnoreCase));
}

public static class PriceListStatusConstants
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string UnderReview = "UnderReview";
    public const string RevisionRequested = "RevisionRequested";
    public const string Rejected = "Rejected";
    public const string Approved = "Approved";
    public const string Effective = "Effective";
    public const string Superseded = "Superseded";
    public const string Expired = "Expired";

    public static readonly IReadOnlyList<string> All =
    [
        Draft,
        Submitted,
        UnderReview,
        RevisionRequested,
        Rejected,
        Approved,
        Effective,
        Superseded,
        Expired
    ];

    public static readonly IReadOnlyList<string> EditableStatuses =
    [
        Draft,
        RevisionRequested,
        Rejected
    ];

    public static readonly IReadOnlyList<string> VersionableStatuses =
    [
        Approved,
        Effective,
        Expired,
        Superseded
    ];

    public static readonly IReadOnlyList<string> OpenVersionStatuses =
    [
        Draft,
        Submitted,
        UnderReview,
        RevisionRequested,
        Approved
    ];

    public static bool IsEditable(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        EditableStatuses.Any(x => string.Equals(x, status.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool CanCreateNewVersion(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        VersionableStatuses.Any(x => string.Equals(x, status.Trim(), StringComparison.OrdinalIgnoreCase));

    public static bool IsOpenVersion(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        OpenVersionStatuses.Any(x => string.Equals(x, status.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string GetVietnameseLabel(string? status) => status?.Trim() switch
    {
        Draft => "Bản nháp",
        Submitted => "Đã gửi duyệt",
        UnderReview => "Đang thẩm định",
        RevisionRequested => "Yêu cầu chỉnh sửa",
        Rejected => "Từ chối",
        Approved => "Đã phê duyệt",
        Effective => "Đang hiệu lực",
        Superseded => "Đã thay thế",
        Expired => "Hết hiệu lực",
        _ => status ?? "Không xác định"
    };
}
