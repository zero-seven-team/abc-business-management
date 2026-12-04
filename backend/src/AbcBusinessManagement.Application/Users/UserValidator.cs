using System.Text.RegularExpressions;
using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.DTOs.Users;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;

namespace AbcBusinessManagement.Application.Users;

public static partial class UserValidator
{
    [GeneratedRegex(@"^[A-Z0-9-]{3,30}$", RegexOptions.CultureInvariant)]
    private static partial Regex EmployeeCodeRegex();

    [GeneratedRegex(@"^[a-z0-9._-]{3,50}$", RegexOptions.CultureInvariant)]
    private static partial Regex UsernameRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    public static void ValidateCreate(
        CreateUserRequest? request,
        out string employeeCode,
        out string username,
        out string fullName,
        out string email,
        out string role,
        out string department)
    {
        var errors = new Dictionary<string, string[]>();

        employeeCode = request?.EmployeeCode?.Trim().ToUpperInvariant() ?? string.Empty;
        username = request?.Username?.Trim().ToLowerInvariant() ?? string.Empty;
        fullName = request?.FullName?.Trim() ?? string.Empty;
        email = request?.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        role = string.Empty;
        department = request?.Department?.Trim() ?? string.Empty;

        if (request is null)
        {
            errors["request"] = ["Dữ liệu tạo người dùng không được để trống."];
            throw new RequestValidationException(errors);
        }

        if (!EmployeeCodeRegex().IsMatch(employeeCode))
        {
            errors["employeeCode"] = ["Mã nhân viên phải gồm 3-30 ký tự chữ in hoa, chữ số hoặc dấu gạch ngang (ví dụ: NV-KD-002)."];
        }

        if (!UsernameRegex().IsMatch(username))
        {
            errors["username"] = ["Tên đăng nhập phải gồm 3-50 ký tự chữ thường, chữ số hoặc dấu chấm/gạch dưới/gạch ngang."];
        }

        if (fullName.Length is < 2 or > 150)
        {
            errors["fullName"] = ["Họ và tên phải có độ dài từ 2 đến 150 ký tự."];
        }

        if (email.Length > 150 || !EmailRegex().IsMatch(email))
        {
            errors["email"] = ["Địa chỉ email không hợp lệ."];
        }

        if (!IsStrongPassword(request.Password))
        {
            errors["password"] = ["Mật khẩu phải có ít nhất 8 ký tự, bao gồm chữ hoa, chữ thường và chữ số."];
        }

        if (!RoleConstants.IsValid(request.Role))
        {
            errors["role"] = [$"Vai trò không hợp lệ. Chỉ chấp nhận: {string.Join(", ", RoleConstants.All)}."];
        }
        else
        {
            role = RoleConstants.Normalize(request.Role);
            if (string.IsNullOrWhiteSpace(department))
            {
                department = RoleConstants.GetDefaultDepartment(role);
            }
        }

        if (department.Length is < 2 or > 100)
        {
            errors["department"] = ["Tên phòng ban phải có độ dài từ 2 đến 100 ký tự."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    public static void ValidateUpdate(
        UpdateUserRequest? request,
        out string fullName,
        out string email,
        out string role,
        out string department,
        out string? newPassword)
    {
        var errors = new Dictionary<string, string[]>();

        fullName = request?.FullName?.Trim() ?? string.Empty;
        email = request?.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        role = string.Empty;
        department = request?.Department?.Trim() ?? string.Empty;
        newPassword = string.IsNullOrEmpty(request?.NewPassword) ? null : request.NewPassword;

        if (request is null)
        {
            errors["request"] = ["Dữ liệu cập nhật người dùng không được để trống."];
            throw new RequestValidationException(errors);
        }

        if (fullName.Length is < 2 or > 150)
        {
            errors["fullName"] = ["Họ và tên phải có độ dài từ 2 đến 150 ký tự."];
        }

        if (email.Length > 150 || !EmailRegex().IsMatch(email))
        {
            errors["email"] = ["Địa chỉ email không hợp lệ."];
        }

        if (!RoleConstants.IsValid(request.Role))
        {
            errors["role"] = [$"Vai trò không hợp lệ. Chỉ chấp nhận: {string.Join(", ", RoleConstants.All)}."];
        }
        else
        {
            role = RoleConstants.Normalize(request.Role);
            if (string.IsNullOrWhiteSpace(department))
            {
                department = RoleConstants.GetDefaultDepartment(role);
            }
        }

        if (department.Length is < 2 or > 100)
        {
            errors["department"] = ["Tên phòng ban phải có độ dài từ 2 đến 100 ký tự."];
        }

        if (newPassword is not null && !IsStrongPassword(newPassword))
        {
            errors["newPassword"] = ["Mật khẩu mới phải có ít nhất 8 ký tự, bao gồm chữ hoa, chữ thường và chữ số."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    public static string ValidateStatus(UpdateUserStatusRequest? request)
    {
        var raw = request?.Status?.Trim() ?? string.Empty;
        if (string.Equals(raw, User.ActiveStatus, StringComparison.OrdinalIgnoreCase))
        {
            return User.ActiveStatus;
        }

        if (string.Equals(raw, User.LockedStatus, StringComparison.OrdinalIgnoreCase))
        {
            return User.LockedStatus;
        }

        throw new RequestValidationException(new Dictionary<string, string[]>
        {
            ["status"] = ["Trạng thái tài khoản chỉ chấp nhận 'Active' hoặc 'Locked'."]
        });
    }

    public static bool IsStrongPassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 100)
        {
            return false;
        }

        var hasUpper = false;
        var hasLower = false;
        var hasDigit = false;
        foreach (var ch in password)
        {
            if (char.IsUpper(ch)) hasUpper = true;
            else if (char.IsLower(ch)) hasLower = true;
            else if (char.IsDigit(ch)) hasDigit = true;
        }

        return hasUpper && hasLower && hasDigit;
    }
}
