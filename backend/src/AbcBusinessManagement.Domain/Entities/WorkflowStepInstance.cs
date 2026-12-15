using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.Domain.Entities;

public class WorkflowStepInstance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkflowInstanceId { get; set; }
    public WorkflowInstance? WorkflowInstance { get; set; }

    public int StepOrder { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string RequiredRole { get; set; } = string.Empty;

    public Guid AssigneeUserId { get; set; }
    public User? AssigneeUser { get; set; }
    public string AssigneeName { get; set; } = string.Empty;

    public string Status { get; set; } = WorkflowStepStatuses.Pending;
    public string? Decision { get; set; }
    public string? Comment { get; set; }

    public Guid? ActedByUserId { get; set; }
    public User? ActedByUser { get; set; }
    public string? ActedByName { get; set; }
    public DateTime? ActedAt { get; set; }

    public int Version { get; set; } = 1;
}
