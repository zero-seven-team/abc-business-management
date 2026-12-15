namespace AbcBusinessManagement.Application.DTOs.Workflows;

public sealed class DocumentTypeResponse
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string CodePrefix { get; init; } = string.Empty;
    public bool RequiresApproval { get; init; }
    public bool RequiresESign { get; init; }
    public bool IsActive { get; init; }
    public string? Description { get; init; }
    public Guid? ActiveWorkflowDefinitionId { get; init; }
    public string? ActiveWorkflowName { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}

public sealed class CreateDocumentTypeRequest
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string CodePrefix { get; init; } = string.Empty;
    public bool RequiresApproval { get; init; } = true;
    public bool RequiresESign { get; init; }
    public string? Description { get; init; }
}

public sealed class UpdateDocumentTypeRequest
{
    public string Name { get; init; } = string.Empty;
    public string CodePrefix { get; init; } = string.Empty;
    public bool RequiresApproval { get; init; } = true;
    public bool RequiresESign { get; init; }
    public bool IsActive { get; init; } = true;
    public string? Description { get; init; }
}
