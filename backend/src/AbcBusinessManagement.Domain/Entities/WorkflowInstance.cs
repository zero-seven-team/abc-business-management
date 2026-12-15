using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.Domain.Entities;

public class WorkflowInstance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string DocumentTypeCode { get; set; } = string.Empty;
    public Guid DocumentId { get; set; }
    public string DocumentCode { get; set; } = string.Empty;
    public string DocumentTitle { get; set; } = string.Empty;

    public Guid WorkflowDefinitionId { get; set; }
    public WorkflowDefinition? WorkflowDefinition { get; set; }
    public int WorkflowDefinitionVersion { get; set; }

    public string Status { get; set; } = WorkflowInstanceStatuses.InProgress;
    public int CurrentStepOrder { get; set; } = 1;

    public Guid SubmittedByUserId { get; set; }
    public User? SubmittedByUser { get; set; }
    public string SubmittedByName { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    public string? IdempotencyKey { get; set; }
    public int Version { get; set; } = 1;

    public ICollection<WorkflowStepInstance> Steps { get; set; } = new List<WorkflowStepInstance>();
}
