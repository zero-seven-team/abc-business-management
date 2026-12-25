namespace AbcBusinessManagement.Domain.Constants;

public static class ServiceCategories
{
    public const string ContainerOps = "CONTAINER_OPS";
    public const string Transport = "TRANSPORT";
    public const string Warehousing = "WAREHOUSING";
    public const string Handling = "HANDLING";

    public static readonly IReadOnlyList<string> All =
    [
        ContainerOps,
        Transport,
        Warehousing,
        Handling
    ];

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        All.Any(x => string.Equals(x, value.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string value) =>
        All.First(x => string.Equals(x, value.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string GetDisplayName(string category) => category.Trim().ToUpperInvariant() switch
    {
        ContainerOps => "Khai thác Container & Cảng",
        Transport => "Vận chuyển hàng hóa",
        Warehousing => "Lưu kho & bãi",
        Handling => "Bốc xếp & vận hành thiết bị",
        _ => category
    };
}

public static class UnitOfMeasures
{
    public const string Container = "CONTAINER";
    public const string Ton = "TON";
    public const string Trip = "TRIP";
    public const string StorageDay = "STORAGE_DAY";
    public const string EquipmentHour = "EQUIPMENT_HOUR";

    public static readonly IReadOnlyList<string> All =
    [
        Container,
        Ton,
        Trip,
        StorageDay,
        EquipmentHour
    ];

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        All.Any(x => string.Equals(x, value.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string Normalize(string value) =>
        All.First(x => string.Equals(x, value.Trim(), StringComparison.OrdinalIgnoreCase));

    public static string GetDisplayName(string unit) => unit.Trim().ToUpperInvariant() switch
    {
        Container => "Container",
        Ton => "Tấn hàng",
        Trip => "Chuyến",
        StorageDay => "Ngày lưu kho",
        EquipmentHour => "Giờ thiết bị",
        _ => unit
    };
}

public sealed record StandardServiceTemplate(
    string ServiceCode,
    string ServiceName,
    string ServiceCategory,
    string UnitOfMeasure,
    decimal DefaultVatRate);

public static class ServiceCatalogDefaults
{
    public static readonly IReadOnlyList<StandardServiceTemplate> Items =
    [
        new("DV-CONT-20", "Khai thác nâng hạ container 20ft", ServiceCategories.ContainerOps, UnitOfMeasures.Container, 8m),
        new("DV-CONT-40", "Khai thác nâng hạ container 40ft", ServiceCategories.ContainerOps, UnitOfMeasures.Container, 8m),
        new("DV-CANG-NANGHA", "Vận hành cẩu bãi & xếp dỡ cảng", ServiceCategories.ContainerOps, UnitOfMeasures.EquipmentHour, 8m),
        new("DV-VC-NOIDIA", "Vận chuyển hàng hóa đường bộ nội địa", ServiceCategories.Transport, UnitOfMeasures.Trip, 8m),
        new("DV-VC-CONT20", "Vận chuyển container 20ft cảng - kho", ServiceCategories.Transport, UnitOfMeasures.Container, 8m),
        new("DV-VC-CONT40", "Vận chuyển container 40ft cảng - kho", ServiceCategories.Transport, UnitOfMeasures.Container, 8m),
        new("DV-LK-KHO", "Lưu kho tiêu chuẩn theo ngày", ServiceCategories.Warehousing, UnitOfMeasures.StorageDay, 8m),
        new("DV-LK-BAI", "Lưu bãi container ngoài trời", ServiceCategories.Warehousing, UnitOfMeasures.StorageDay, 8m),
        new("DV-LK-LANH", "Lưu kho lạnh kiểm soát nhiệt độ", ServiceCategories.Warehousing, UnitOfMeasures.StorageDay, 8m),
        new("DV-BX-TON", "Bốc xếp hàng rời theo tấn", ServiceCategories.Handling, UnitOfMeasures.Ton, 8m),
        new("DV-BX-CONT", "Đóng rút hàng container tại kho", ServiceCategories.Handling, UnitOfMeasures.Container, 8m),
        new("DV-TB-XENANG", "Thuê xe nâng & thiết bị vận hành", ServiceCategories.Handling, UnitOfMeasures.EquipmentHour, 8m)
    ];
}
