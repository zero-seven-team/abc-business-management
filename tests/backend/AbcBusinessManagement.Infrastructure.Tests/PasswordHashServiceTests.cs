using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Authentication;

namespace AbcBusinessManagement.Infrastructure.Tests;

public sealed class PasswordHashServiceTests
{
    private readonly PasswordHashService service = new();

    private static User SampleUser() => new()
    {
        Id = Guid.NewGuid(),
        EmployeeCode = "NV-KD-099",
        Username = "test.user",
        FullName = "Người dùng kiểm thử",
        Email = "test.user@abclogistics.vn",
        Role = RoleConstants.Sales,
        Department = "Phòng Kinh doanh",
        Status = User.ActiveStatus
    };

    [Fact]
    public void HashPassword_GeneratesUniqueSaltedHashesAndVerifiesCorrectPassword()
    {
        var user = SampleUser();

        var hash1 = service.HashPassword(user, "Sales@2026");
        var hash2 = service.HashPassword(user, "Sales@2026");

        Assert.NotEqual("Sales@2026", hash1);
        Assert.NotEqual(hash1, hash2);
        Assert.True(service.VerifyPassword(user, hash1, "Sales@2026"));
        Assert.True(service.VerifyPassword(user, hash2, "Sales@2026"));
        Assert.False(service.VerifyPassword(user, hash1, "WrongPass123"));
    }

    [Theory]
    [InlineData("", "Sales@2026")]
    [InlineData("   ", "Sales@2026")]
    [InlineData("AQAAAAIAAYagAAAAE...", "")]
    public void VerifyPassword_BlankHashOrPassword_ReturnsFalse(string hash, string plain)
    {
        var user = SampleUser();

        Assert.False(service.VerifyPassword(user, hash, plain));
    }
}
