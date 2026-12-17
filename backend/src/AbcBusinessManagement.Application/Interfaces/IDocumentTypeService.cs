using AbcBusinessManagement.Application.DTOs.Workflows;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IDocumentTypeService
{
    Task<IReadOnlyList<DocumentTypeResponse>> GetAllAsync(
        bool activeOnly = false,
        CancellationToken cancellationToken = default);

    Task<DocumentTypeResponse> CreateAsync(
        CreateDocumentTypeRequest request,
        CancellationToken cancellationToken = default);

    Task<DocumentTypeResponse> UpdateAsync(
        Guid id,
        UpdateDocumentTypeRequest request,
        CancellationToken cancellationToken = default);
}
