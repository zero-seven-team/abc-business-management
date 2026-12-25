using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Users;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Application.Users;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class UserService(
    ApplicationDbContext dbContext,
    IPasswordHashService passwordHashService,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService) : IUserService
{
    public async Task<PagedResult<UserResponse>> GetUsersAsync(
        UserQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => query.PageSize
        };

        var users = dbContext.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            users = users.Where(x =>
                EF.Functions.ILike(x.EmployeeCode, pattern) ||
                EF.Functions.ILike(x.Username, pattern) ||
                EF.Functions.ILike(x.FullName, pattern) ||
                EF.Functions.ILike(x.Email, pattern));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var role = query.Role.Trim();
            users = users.Where(x => EF.Functions.ILike(x.Role, role));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            users = users.Where(x => EF.Functions.ILike(x.Status, status));
        }

        var totalItems = await users.CountAsync(cancellationToken);

        var items = await users
            .OrderBy(x => x.EmployeeCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new UserResponse
            {
                Id = x.Id,
                EmployeeCode = x.EmployeeCode,
                Username = x.Username,
                FullName = x.FullName,
                Email = x.Email,
                Role = x.Role,
                Department = x.Department,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<UserResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public async Task<UserResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (user is null)
        {
            throw new DomainException("USER_NOT_FOUND", $"Không tìm thấy người dùng với mã định danh '{id}'.");
        }

        return MapUser(user);
    }

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        UserValidator.ValidateCreate(
            request,
            out var employeeCode,
            out var username,
            out var fullName,
            out var email,
            out var role,
            out var department);

        var conflict = await dbContext.Users
            .AsNoTracking()
            .Where(x =>
                x.EmployeeCode.ToUpper() == employeeCode ||
                x.Username.ToLower() == username ||
                x.Email.ToLower() == email)
            .Select(x => new { x.EmployeeCode, x.Username, x.Email })
            .FirstOrDefaultAsync(cancellationToken);

        if (conflict is not null)
        {
            if (string.Equals(conflict.EmployeeCode, employeeCode, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException("USER_CONFLICT", $"Mã nhân viên '{employeeCode}' đã tồn tại trong hệ thống.");
            }

            if (string.Equals(conflict.Username, username, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException("USER_CONFLICT", $"Tên đăng nhập '{username}' đã được sử dụng.");
            }

            throw new DomainException("USER_CONFLICT", $"Địa chỉ email '{email}' đã được sử dụng.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            EmployeeCode = employeeCode,
            Username = username,
            FullName = fullName,
            Email = email,
            Role = role,
            Department = department,
            Status = User.ActiveStatus,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
        user.PasswordHash = passwordHashService.HashPassword(user, request.Password);

        dbContext.Users.Add(user);
        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.User,
            EntityId = user.Id,
            EntityCode = user.Username,
            Action = AuditActionConstants.Actions.Create,
            PreviousStatus = null,
            NewStatus = user.Status,
            NewValues = CreateSnapshot(user),
            Note = $"Tạo tài khoản nhân viên {user.EmployeeCode} ({user.Role})."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new DomainException("USER_CONFLICT", "Mã nhân viên, tên đăng nhập hoặc email đã tồn tại trong hệ thống.");
        }

        return MapUser(user);
    }

    public async Task<UserResponse> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        UserValidator.ValidateUpdate(
            request,
            out var fullName,
            out var email,
            out var role,
            out var department,
            out var newPassword);

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({740202605L})",
                cancellationToken);
        }

        var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (user is null)
        {
            throw new DomainException("USER_NOT_FOUND", $"Không tìm thấy người dùng với mã định danh '{id}'.");
        }

        // Chặn Quản trị viên tự hạ vai trò của chính mình hoặc hạ vai trò Admin hoạt động cuối cùng
        if (string.Equals(user.Role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
        {
            if (currentUserService.UserId.HasValue && currentUserService.UserId.Value == user.Id)
            {
                throw new DomainException(
                    "ADMIN_ROLE_CHANGE_FORBIDDEN",
                    "Quản trị viên không thể tự hạ vai trò Quản trị hệ thống của chính mình.");
            }

            var otherActiveAdmins = await dbContext.Users
                .AsNoTracking()
                .CountAsync(
                    x => x.Id != user.Id &&
                         x.Role == RoleConstants.Admin &&
                         x.Status == User.ActiveStatus,
                    cancellationToken);

            if (otherActiveAdmins == 0)
            {
                throw new DomainException(
                    "ADMIN_ROLE_CHANGE_FORBIDDEN",
                    "Không thể hạ vai trò của Quản trị viên đang hoạt động cuối cùng trong hệ thống.");
            }
        }

        var emailInUse = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(x => x.Id != id && x.Email.ToLower() == email, cancellationToken);

        if (emailInUse)
        {
            throw new DomainException("USER_CONFLICT", $"Địa chỉ email '{email}' đã được sử dụng bởi tài khoản khác.");
        }

        var oldSnapshot = CreateSnapshot(user);

        user.FullName = fullName;
        user.Email = email;
        user.Role = role;
        user.Department = department;
        if (newPassword is not null)
        {
            user.PasswordHash = passwordHashService.HashPassword(user, newPassword);
        }
        user.UpdatedAt = DateTime.UtcNow;

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.User,
            EntityId = user.Id,
            EntityCode = user.Username,
            Action = AuditActionConstants.Actions.Update,
            PreviousStatus = user.Status,
            NewStatus = user.Status,
            OldValues = oldSnapshot,
            NewValues = CreateSnapshot(user),
            Note = newPassword is null
                ? $"Cập nhật thông tin và phân quyền tài khoản {user.Username}."
                : $"Cập nhật thông tin, phân quyền và đặt lại mật khẩu tài khoản {user.Username}."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException("USER_CONFLICT", "Địa chỉ email đã được sử dụng bởi tài khoản khác.");
        }

        return MapUser(user);
    }

    public async Task<UserResponse> UpdateStatusAsync(
        Guid id,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var newStatus = UserValidator.ValidateStatus(request);

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({740202605L})",
                cancellationToken);
        }

        var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (user is null)
        {
            throw new DomainException("USER_NOT_FOUND", $"Không tìm thấy người dùng với mã định danh '{id}'.");
        }

        if (currentUserService.UserId.HasValue &&
            currentUserService.UserId.Value == user.Id &&
            string.Equals(newStatus, User.LockedStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "SELF_LOCK_FORBIDDEN",
                "Quản trị viên không thể tự khóa tài khoản đang đăng nhập của chính mình.");
        }

        if (string.Equals(user.Role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(newStatus, User.LockedStatus, StringComparison.OrdinalIgnoreCase))
        {
            var otherActiveAdmins = await dbContext.Users
                .AsNoTracking()
                .CountAsync(
                    x => x.Id != user.Id &&
                         x.Role == RoleConstants.Admin &&
                         x.Status == User.ActiveStatus,
                    cancellationToken);

            if (otherActiveAdmins == 0)
            {
                throw new DomainException(
                    "LAST_ADMIN_LOCK_FORBIDDEN",
                    "Không thể khóa tài khoản Quản trị viên đang hoạt động cuối cùng trong hệ thống.");
            }
        }

        var previousStatus = user.Status;
        var oldSnapshot = CreateSnapshot(user);

        user.Status = newStatus;
        user.UpdatedAt = DateTime.UtcNow;

        var defaultNote = newStatus == User.LockedStatus
            ? $"Khóa tài khoản {user.Username}."
            : $"Mở khóa tài khoản {user.Username}.";

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.User,
            EntityId = user.Id,
            EntityCode = user.Username,
            Action = AuditActionConstants.Actions.StatusChange,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            OldValues = oldSnapshot,
            NewValues = CreateSnapshot(user),
            Note = string.IsNullOrWhiteSpace(request.Note) ? defaultNote : request.Note.Trim()
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return MapUser(user);
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation;

    private static object CreateSnapshot(User user) => new
    {
        user.EmployeeCode,
        user.Username,
        user.FullName,
        user.Email,
        user.Role,
        user.Department,
        user.Status
    };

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
