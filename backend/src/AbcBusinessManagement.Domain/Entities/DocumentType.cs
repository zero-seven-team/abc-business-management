using AbcBusinessManagement.Domain.Common;

namespace AbcBusinessManagement.Domain.Entities;

public class DocumentType : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CodePrefix { get; set; } = string.Empty;
    public bool RequiresApproval { get; set; } = true;
    public bool RequiresESign { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Description { get; set; }

    public ICollection<WorkflowDefinition> WorkflowDefinitions { get; set; } = new List<WorkflowDefinition>();
}
