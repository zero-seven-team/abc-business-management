namespace AbcBusinessManagement.Application.Interfaces;

public interface ICurrentUserService
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    string? Username { get; }
    string? EmployeeCode { get; }
    string? FullName { get; }
    string? Role { get; }
    string ActorDisplay { get; }
    string? TraceId { get; }
}
