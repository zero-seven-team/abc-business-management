using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Application.DTOs.Workflows;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IContractService
{
    Task<PagedResult<ContractSummaryResponse>> GetContractsAsync(
        ContractQueryRequest query,
        CancellationToken cancellationToken = default);

    Task<ContractDetailResponse> CreateDraftAsync(
        CreateContractRequest request,
        CancellationToken cancellationToken = default);

    Task<ContractDetailResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ContractDetailResponse> UpdateAsync(
        Guid id,
        UpdateContractRequest request,
        CancellationToken cancellationToken = default);

    Task<SubmitContractResponse> SubmitAsync(
        Guid id,
        SubmitContractRequest? request = null,
        string? idempotencyKey = null,
        CancellationToken cancellationToken = default);

    Task<ContractDetailResponse> CloneAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
