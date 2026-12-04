namespace AbcBusinessManagement.Domain.Constants;

public static class ContractStatusConstants
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string UnderReview = "UnderReview";
    public const string RevisionRequested = "RevisionRequested";
    public const string Approved = "Approved";
    public const string Active = "Active";
    public const string Rejected = "Rejected";
    public const string Expired = "Expired";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All =
    [
        Draft,
        Submitted,
        UnderReview,
        RevisionRequested,
        Approved,
        Active,
        Rejected,
        Expired,
        Cancelled
    ];

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        All.Any(x => string.Equals(x, status.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string status) =>
        All.First(x => string.Equals(x, status.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Quy tắc CTR-01: Chỉ được chỉnh sửa hợp đồng ở trạng thái Draft hoặc RevisionRequested.
    /// </summary>
    public static bool IsEditable(string? status) =>
        string.Equals(status, Draft, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, RevisionRequested, StringComparison.OrdinalIgnoreCase);
}
