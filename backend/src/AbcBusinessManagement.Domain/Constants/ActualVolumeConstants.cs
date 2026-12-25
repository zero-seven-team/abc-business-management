namespace AbcBusinessManagement.Domain.Constants;

public static class ActualVolumeStatusConstants
{
    public const string DocumentSequenceTypeCode = "ACTUAL_VOLUME";
    public const string CodePrefix = "SL";

    public const string Draft = "Draft";
    public const string Reconciled = "Reconciled";
    public const string Locked = "Locked";

    public static readonly IReadOnlyList<string> All =
    [
        Draft,
        Reconciled,
        Locked
    ];

    public static string GetVietnameseLabel(string? status) => status?.Trim() switch
    {
        Draft => "Đang nhập liệu",
        Reconciled => "Đã đối soát",
        Locked => "Đã khóa kỳ",
        _ => status ?? "Không xác định"
    };
}
