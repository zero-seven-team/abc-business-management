namespace AbcBusinessManagement.Application.DTOs.Workflows;

public sealed class WorkflowAssigneeOptionResponse
{
    public Guid Id { get; init; }
    public string EmployeeCode { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public string ActorDisplay { get; init; } = string.Empty;
}
