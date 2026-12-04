using AbcBusinessManagement.Domain.Common;

namespace AbcBusinessManagement.Domain.Entities;

public class User : BaseEntity
{
    public const string ActiveStatus = "Active";
    public const string LockedStatus = "Locked";

    public string EmployeeCode { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Status { get; set; } = ActiveStatus;

    public string ActorDisplay => $"{EmployeeCode} | {FullName}";
}
