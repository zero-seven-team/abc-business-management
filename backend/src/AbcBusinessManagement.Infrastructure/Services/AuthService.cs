using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Auth;
using AbcBusinessManagement.Application.DTOs.Users;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class AuthService(
    ApplicationDbContext dbContext,
    IPasswordHashService passwordHashService,
    ITokenService tokenService,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService) : IAuthService
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        var identifier = request?.Username?.Trim().ToLowerInvariant() ?? string.Empty;
        var password = request?.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(identifier))
        {
            errors["username"] = ["Vui lòng nhập tên đăng nhập hoặc email."];
        }

        if (string.IsNullOrEmpty(password))
        {
            errors["password"] = ["Vui lòng nhập mật khẩu."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }

        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Username.ToLower() == identifier || x.Email.ToLower() == identifier,
                cancellationToken);

        if (user is null || !passwordHashService.VerifyPassword(user, user.PasswordHash, password))
        {
            throw new DomainException(
                "INVALID_CREDENTIALS",
                "Tên đăng nhập hoặc mật khẩu không chính xác.");
        }

        if (!string.Equals(user.Status, User.ActiveStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "ACCOUNT_LOCKED",
                "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị hệ thống.");
        }

        var token = tokenService.CreateAccessToken(user);

        await auditLogService.RecordStandaloneAsync(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.Auth,
            EntityId = user.Id,
            EntityCode = user.Username,
            Action = AuditActionConstants.Actions.Login,
            ActorId = user.Id,
            ActorName = user.ActorDisplay,
            ActorRole = user.Role,
            NewStatus = user.Status,
            Note = "Đăng nhập hệ thống thành công."
        }, cancellationToken);

        return new LoginResponse
        {
            AccessToken = token.AccessToken,
            TokenType = "Bearer",
            ExpiresAt = token.ExpiresAt,
            User = MapUser(user)
        };
    }

    public async Task<UserResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        if (!currentUserService.IsAuthenticated || currentUserService.UserId is null)
        {
            throw new DomainException("UNAUTHORIZED", "Vui lòng đăng nhập để sử dụng chức năng này.");
        }

        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == currentUserService.UserId.Value, cancellationToken);

        if (user is null)
        {
            throw new DomainException("UNAUTHORIZED", "Phiên đăng nhập không hợp lệ.");
        }

        if (!string.Equals(user.Status, User.ActiveStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "ACCOUNT_LOCKED",
                "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị hệ thống.");
        }

        return MapUser(user);
    }

    private static UserResponse MapUser(User user) => new()
    {
        Id = user.Id,
        EmployeeCode = user.EmployeeCode,
        Username = user.Username,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role,
        Department = user.Department,
        Status = user.Status,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };
}
