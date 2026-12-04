using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.DTOs.Users;
using AbcBusinessManagement.Application.Users;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.UnitTests;

public sealed class UserValidationTests
{
    private static CreateUserRequest ValidCreateRequest() => new()
    {
        EmployeeCode = "  nv-kd-010  ",
        Username = "  Minh.Tran  ",
        FullName = "  Trần Văn Minh  ",
        Email = "  Minh.Tran@AbcLogistics.vn  ",
        Password = "Password123",
        Role = "sales",
        Department = ""
    };

    [Fact]
    public void ValidateCreate_ValidRequest_NormalizesAndAssignsDefaultDepartment()
    {
        UserValidator.ValidateCreate(
            ValidCreateRequest(),
            out var employeeCode,
            out var username,
            out var fullName,
            out var email,
            out var role,
            out var department);

        Assert.Equal("NV-KD-010", employeeCode);
        Assert.Equal("minh.tran", username);
        Assert.Equal("Trần Văn Minh", fullName);
        Assert.Equal("minh.tran@abclogistics.vn", email);
        Assert.Equal(RoleConstants.Sales, role);
        Assert.Equal("Phòng Kinh doanh", department);
    }

    [Fact]
    public void ValidateCreate_NullRequest_ThrowsValidationException()
    {
        var ex = Assert.Throws<RequestValidationException>(() =>
            UserValidator.ValidateCreate(null, out _, out _, out _, out _, out _, out _));

        Assert.Contains("request", ex.Errors.Keys);
    }

    [Theory]
    [InlineData("short1")]
    [InlineData("alllowercase123")]
    [InlineData("ALLUPPERCASE123")]
    [InlineData("NoDigitsPassword")]
    [InlineData("")]
    public void ValidateCreate_WeakPassword_IsRejected(string weakPassword)
    {
        var req = ValidCreateRequest();
        req.Password = weakPassword;

        var ex = Assert.Throws<RequestValidationException>(() =>
            UserValidator.ValidateCreate(req, out _, out _, out _, out _, out _, out _));

        Assert.Equal(["password"], ex.Errors.Keys);
    }

    [Fact]
    public void ValidateCreate_InvalidEmployeeCodeUsernameEmailAndRole_ReportsAllErrors()
    {
        var req = new CreateUserRequest
        {
            EmployeeCode = "a!",
            Username = "ab",
            FullName = "A",
            Email = "khong-hop-le",
            Password = "Password123",
            Role = "SuperHacker",
            Department = "X"
        };

        var ex = Assert.Throws<RequestValidationException>(() =>
            UserValidator.ValidateCreate(req, out _, out _, out _, out _, out _, out _));

        foreach (var key in new[] { "employeeCode", "username", "fullName", "email", "role", "department" })
        {
            Assert.Contains(key, ex.Errors.Keys);
        }
    }

    [Fact]
    public void ValidateUpdate_NullOrEmptyNewPassword_IsAllowedAndPreservesRoleNormalization()
    {
        var req = new UpdateUserRequest
        {
            FullName = "  Lê Thị Mai Chi  ",
            Email = "  CHI.LE@ABCLOGISTICS.VN ",
            Role = "accounting",
            Department = null,
            NewPassword = ""
        };

        UserValidator.ValidateUpdate(
            req,
            out var fullName,
            out var email,
            out var role,
            out var department,
            out var newPassword);

        Assert.Equal("Lê Thị Mai Chi", fullName);
        Assert.Equal("chi.le@abclogistics.vn", email);
        Assert.Equal(RoleConstants.Accounting, role);
        Assert.Equal("Phòng Kế toán", department);
        Assert.Null(newPassword);
    }

    [Fact]
    public void ValidateUpdate_WeakNewPassword_IsRejected()
    {
        var req = new UpdateUserRequest
        {
            FullName = "Nguyễn Văn An",
            Email = "an.nguyen@abclogistics.vn",
            Role = RoleConstants.Sales,
            Department = "Phòng Kinh doanh",
            NewPassword = "weak"
        };

        var ex = Assert.Throws<RequestValidationException>(() =>
            UserValidator.ValidateUpdate(req, out _, out _, out _, out _, out _));

        Assert.Equal(["newPassword"], ex.Errors.Keys);
    }

    [Theory]
    [InlineData("active", "Active")]
    [InlineData("LOCKED", "Locked")]
    public void ValidateStatus_ValidValues_ReturnsNormalizedStatus(string input, string expected)
    {
        var status = UserValidator.ValidateStatus(new UpdateUserStatusRequest { Status = input });
        Assert.Equal(expected, status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Deleted")]
    [InlineData("Suspended")]
    public void ValidateStatus_InvalidValues_IsRejected(string input)
    {
        var ex = Assert.Throws<RequestValidationException>(() =>
            UserValidator.ValidateStatus(new UpdateUserStatusRequest { Status = input }));

        Assert.Equal(["status"], ex.Errors.Keys);
    }
}
