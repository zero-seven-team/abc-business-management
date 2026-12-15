namespace AbcBusinessManagement.Domain.Entities;

public class WorkflowStepDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkflowDefinitionId { get; set; }
    public WorkflowDefinition? WorkflowDefinition { get; set; }

    public int StepOrder { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string RequiredRole { get; set; } = string.Empty;
    public Guid? DefaultAssigneeUserId { get; set; }
    public User? DefaultAssigneeUser { get; set; }
    public bool AllowReassign { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
