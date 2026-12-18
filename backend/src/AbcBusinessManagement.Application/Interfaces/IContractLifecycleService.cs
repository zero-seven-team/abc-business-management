using AbcBusinessManagement.Application.DTOs.Workflows;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IContractLifecycleService
{
    Task<ContractLifecycleRunResult> RunAsync(
        DateOnly? asOfDate = null,
        bool isManualTrigger = false,
        CancellationToken cancellationToken = default);
}
