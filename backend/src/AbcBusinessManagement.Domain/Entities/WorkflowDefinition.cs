using AbcBusinessManagement.Domain.Common;

namespace AbcBusinessManagement.Domain.Entities;

public class WorkflowDefinition : BaseEntity
{
    public Guid DocumentTypeId { get; set; }
    public DocumentType? DocumentType { get; set; }

    public string Name { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public bool IsActive { get; set; }
    public string? Description { get; set; }
    public string CreatedBy { get; set; } = string.Empty;

    public ICollection<WorkflowStepDefinition> Steps { get; set; } = new List<WorkflowStepDefinition>();
}
