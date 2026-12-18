namespace AbcBusinessManagement.Application.Interfaces;

public interface IDocumentCodeGenerator
{
    Task<string> GenerateNextCodeAsync(
        string documentTypeCode,
        string prefix,
        CancellationToken cancellationToken = default);
}
