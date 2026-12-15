using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;

namespace AbcBusinessManagement.Infrastructure.Persistence;

internal static class UserSeedData
{
    private static readonly DateTime SeedDate = new(2026, 11, 6, 0, 0, 0, DateTimeKind.Utc);

    public static readonly User[] Users =
    [
        new()
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222201"),
            EmployeeCode = "QT-001",
            Username = "admin",
            FullName = "Quản trị hệ thống",
            Email = "admin@abclogistics.vn",
            // Admin@123
            PasswordHash = "AQAAAAIAAYagAAAAEPdFayMPkpUxFsu/JJzc78spIEs5ui9ulzDcpXfvw5Sq7UJhYAuU7/bQvSGGsiQVDA==",
            Role = RoleConstants.Admin,
            Department = "Quản trị hệ thống",
            Status = User.ActiveStatus,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222202"),
            EmployeeCode = "NV-KD-001",
            Username = "an.nguyen",
            FullName = "Nguyễn Văn An",
            Email = "an.nguyen@abclogistics.vn",
            // Sales@123
            PasswordHash = "AQAAAAIAAYagAAAAEEUbFaFWGqZ2/aXuMz8AoYxYCabnx2RkDTWRj5+/txojJIloOIjTDfT8coKGAWbgRQ==",
            Role = RoleConstants.Sales,
            Department = "Phòng Kinh doanh",
            Status = User.ActiveStatus,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222203"),
            EmployeeCode = "NV-KT-001",
            Username = "binh.tran",
            FullName = "Trần Quốc Bình",
            Email = "binh.tran@abclogistics.vn",
            // Ops@123
            PasswordHash = "AQAAAAIAAYagAAAAEJDDeW1s6/mBubrFbLtTvaQuQTP5/Mi3p5vlm5sPc1Wx6JYgWX1uFsT+g98DNNiinQ==",
            Role = RoleConstants.Operations,
            Department = "Phòng Khai thác",
            Status = User.ActiveStatus,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222204"),
            EmployeeCode = "NV-KE-001",
            Username = "chi.le",
            FullName = "Lê Thị Mai Chi",
            Email = "chi.le@abclogistics.vn",
            // Acc@123
            PasswordHash = "AQAAAAIAAYagAAAAEAAaY9K8GuEN+wanmY/SEQJY8ys7M78a30ix4eMNJgqpPqssIFNKJs1wxxTQYKuAxQ==",
            Role = RoleConstants.Accounting,
            Department = "Phòng Kế toán",
            Status = User.ActiveStatus,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222205"),
            EmployeeCode = "NV-PC-001",
            Username = "dung.pham",
            FullName = "Phạm Minh Dũng",
            Email = "dung.pham@abclogistics.vn",
            // Legal@123
            PasswordHash = "AQAAAAIAAYagAAAAEIbBGWgsYGq8o0OCaOP6BPz0Ih92uIBLrb5lcB/qdL/t945o4ZGqeuD1oOnORXVGBg==",
            Role = RoleConstants.Legal,
            Department = "Phòng Pháp chế",
            Status = User.ActiveStatus,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222206"),
            EmployeeCode = "BGD-001",
            Username = "huy.vo",
            FullName = "Võ Hoàng Huy",
            Email = "huy.vo@abclogistics.vn",
            // Director@123
            PasswordHash = "AQAAAAIAAYagAAAAEFrrig5DlfhUcBNN0HK6Yc7Uzhd1+4uLVYsaSodXzH4IrjitoHh000Mr8s72z73F7A==",
            Role = RoleConstants.Management,
            Department = "Ban Giám đốc",
            Status = User.ActiveStatus,
            CreatedAt = SeedDate
        },
        new()
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222207"),
            EmployeeCode = "BGD-002",
            Username = "lan.nguyen",
            FullName = "Nguyễn Thị Lan",
            Email = "lan.nguyen@abclogistics.vn",
            PasswordHash = "AQAAAAIAAYagAAAAEFrrig5DlfhUcBNN0HK6Yc7Uzhd1+4uLVYsaSodXzH4IrjitoHh000Mr8s72z73F7A==",
            Role = RoleConstants.Management,
            Department = "Ban Giám đốc",
            Status = User.ActiveStatus,
            CreatedAt = SeedDate
        }
    ];
}
