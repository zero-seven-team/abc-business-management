using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.Auth;
using AbcBusinessManagement.Application.DTOs.Users;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.IntegrationTests;

/// <summary>
/// Integration test cho PB-02 & PB-03:
/// Đăng nhập JWT với 6 tài khoản phòng ban, xác thực /api/auth/me,
/// ma trận phân quyền RBAC 401/403, quản trị người dùng, khóa/mở khóa và chặn tự khóa.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class AuthAndUsersApiTests(ApiDatabaseFixture fixture)
{
    [Theory]
    [InlineData("admin", "Admin@123", RoleConstants.Admin, "QT-001")]
    [InlineData("admin@abclogistics.vn", "Admin@123", RoleConstants.Admin, "QT-001")]
    [InlineData("an.nguyen", "Sales@123", RoleConstants.Sales, "NV-KD-001")]
    [InlineData("binh.tran", "Ops@123", RoleConstants.Operations, "NV-KT-001")]
    [InlineData("chi.le", "Acc@123", RoleConstants.Accounting, "NV-KE-001")]
    [InlineData("dung.pham", "Legal@123", RoleConstants.Legal, "NV-PC-001")]
    [InlineData("huy.vo", "Director@123", RoleConstants.Management, "BGD-001")]
    public async Task LoginAndGetMe_AllSixSeededAccounts_SucceedsWithExpectedRole(
        string identifier,
        string password,
        string expectedRole,
        string expectedEmployeeCode)
    {
        using var anonymous = fixture.CreateClient();

        var loginResp = await anonymous.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = identifier,
            Password = password
        });

        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var login = await loginResp.Content.ReadFromJsonAsync<LoginResponse>(TestData.Json);
        Assert.NotNull(login);
        Assert.Equal("Bearer", login.TokenType);
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.Equal(expectedRole, login.User.Role);
        Assert.Equal(expectedEmployeeCode, login.User.EmployeeCode);

        anonymous.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.AccessToken);

        var meResp = await anonymous.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResp.StatusCode);
        var me = await meResp.Content.ReadFromJsonAsync<UserResponse>(TestData.Json);
        Assert.Equal(login.User.Id, me!.Id);
        Assert.Equal(expectedRole, me.Role);
    }

    [Fact]
    public async Task Login_InvalidPassword_Returns401InvalidCredentials()
    {
        using var client = fixture.CreateClient();

        var resp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Username = "an.nguyen",
            Password = "WrongPassword@999"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        var problem = await resp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("INVALID_CREDENTIALS", problem!.ErrorCode);
    }

    [Theory]
    [InlineData("/api/auth/me")]
    [InlineData("/api/contracts")]
    [InlineData("/api/customers")]
    [InlineData("/api/users")]
    [InlineData("/api/audit-logs")]
    public async Task ProtectedEndpoints_WithoutToken_Return401(string path)
    {
        using var client = fixture.CreateClient();

        var resp = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Theory]
    [InlineData("an.nguyen", "Sales@123")]
    [InlineData("binh.tran", "Ops@123")]
    [InlineData("chi.le", "Acc@123")]
    [InlineData("dung.pham", "Legal@123")]
    [InlineData("huy.vo", "Director@123")]
    public async Task UsersEndpoint_NonAdminRoles_Return403Forbidden(string username, string password)
    {
        using var client = await fixture.CreateAuthenticatedClientAsync(username, password);

        var resp = await client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task AdminUserManagement_CreateUpdateLockRevokesTokenAndUnlock_WorksEndToEnd()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        var suffix = Guid.NewGuid().ToString("N")[..6];
        var empCode = $"NV-IT-{suffix}".ToUpperInvariant();
        var uname = $"tester.{suffix}";
        Guid? createdUserId = null;

        try
        {
            // 1. Tạo người dùng mới
            var createBody = new CreateUserRequest
            {
                EmployeeCode = empCode,
                Username = uname,
                FullName = "Nguyễn Kiểm Thử",
                Email = $"{uname}@abclogistics.vn",
                Password = "Initial@123",
                Role = RoleConstants.Operations,
                Department = "Phòng Khai thác"
            };

            var createResp = await adminClient.PostAsJsonAsync("/api/users", createBody);
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            var created = await createResp.Content.ReadFromJsonAsync<UserResponse>(TestData.Json);
            Assert.NotNull(created);
            createdUserId = created.Id;
            Assert.Equal(RoleConstants.Operations, created.Role);

            // 2. Tạo trùng username -> 409 USER_CONFLICT
            var dupResp = await adminClient.PostAsJsonAsync("/api/users", createBody);
            Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
            var dupProblem = await dupResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
            Assert.Equal("USER_CONFLICT", dupProblem!.ErrorCode);

            // 3. Cập nhật vai trò + đặt lại mật khẩu
            var updateResp = await adminClient.PutAsJsonAsync($"/api/users/{created.Id}", new UpdateUserRequest
            {
                FullName = "Nguyễn Kiểm Thử (Cập nhật)",
                Email = $"{uname}@abclogistics.vn",
                Role = RoleConstants.Sales,
                Department = "Phòng Kinh doanh",
                NewPassword = "Updated@456"
            });
            Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);

            // 4. Đăng nhập bằng mật khẩu mới
            using var userClient = await fixture.CreateAuthenticatedClientAsync(uname, "Updated@456");
            Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync("/api/auth/me")).StatusCode);

            // 5. Admin khóa tài khoản -> JWT đang dùng bị thu hồi ngay lập tức (403 ACCOUNT_LOCKED)
            var lockResp = await adminClient.PatchAsJsonAsync(
                $"/api/users/{created.Id}/status",
                new UpdateUserStatusRequest { Status = "Locked", Note = "Tạm khóa kiểm thử thu hồi phiên" });
            Assert.Equal(HttpStatusCode.OK, lockResp.StatusCode);

            var revokedResp = await userClient.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.Forbidden, revokedResp.StatusCode);
            var revokedProblem = await revokedResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
            Assert.Equal("ACCOUNT_LOCKED", revokedProblem!.ErrorCode);

            // Đăng nhập lại khi bị khóa -> 403 ACCOUNT_LOCKED
            using var anonClient = fixture.CreateClient();
            var blockedLogin = await anonClient.PostAsJsonAsync("/api/auth/login", new LoginRequest
            {
                Username = uname,
                Password = "Updated@456"
            });
            Assert.Equal(HttpStatusCode.Forbidden, blockedLogin.StatusCode);

            // 6. Mở khóa tài khoản -> đăng nhập thành công lại
            var unlockResp = await adminClient.PatchAsJsonAsync(
                $"/api/users/{created.Id}/status",
                new UpdateUserStatusRequest { Status = "Active", Note = "Mở khóa sau kiểm thử" });
            Assert.Equal(HttpStatusCode.OK, unlockResp.StatusCode);

            var reloginResp = await anonClient.PostAsJsonAsync("/api/auth/login", new LoginRequest
            {
                Username = uname,
                Password = "Updated@456"
            });
            Assert.Equal(HttpStatusCode.OK, reloginResp.StatusCode);

            // 7. Truy vấn phân trang /api/users tìm đúng người dùng vừa tạo
            var searchPage = await adminClient.GetFromJsonAsync<PagedResult<UserResponse>>(
                $"/api/users?search={uname}&page=1&pageSize=10", TestData.Json);
            Assert.NotNull(searchPage);
            Assert.Single(searchPage.Items, x => x.Id == created.Id);
        }
        finally
        {
            if (createdUserId.HasValue)
            {
                await using var db = fixture.CreateDbContext();
                await db.Users.Where(u => u.Id == createdUserId.Value).ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task Admin_CannotLockOwnAccount_Returns422SelfLockForbidden()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        var me = await adminClient.GetFromJsonAsync<UserResponse>("/api/auth/me", TestData.Json);
        Assert.NotNull(me);

        var resp = await adminClient.PatchAsJsonAsync(
            $"/api/users/{me.Id}/status",
            new UpdateUserStatusRequest { Status = "Locked", Note = "Thử tự khóa" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
        var problem = await resp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json);
        Assert.Equal("SELF_LOCK_FORBIDDEN", problem!.ErrorCode);
    }
}
