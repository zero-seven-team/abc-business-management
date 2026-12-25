using AbcBusinessManagement.Application.DTOs.Workflows;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IDocumentLifecycleService
{
    Task<DocumentLifecycleRunResult> RunAsync(
        DateOnly? asOfDate = null,
        bool isManualTrigger = false,
        CancellationToken cancellationToken = default);
}
