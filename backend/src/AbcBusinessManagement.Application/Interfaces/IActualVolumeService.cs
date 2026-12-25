using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.ActualVolumes;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IActualVolumeService
{
    Task<PagedResult<ActualVolumeSummaryResponse>> GetActualVolumesAsync(
        ActualVolumeQueryRequest query,
        CancellationToken cancellationToken = default);

    Task<ActualVolumeDetailResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ContractSuggestedServicesResponse> GetSuggestedServicesAsync(
        Guid contractId,
        DateOnly? asOfDate = null,
        CancellationToken cancellationToken = default);

    Task<ActualVolumeDetailResponse> CreateAsync(
        CreateActualVolumeRequest request,
        CancellationToken cancellationToken = default);

    Task<ActualVolumeDetailResponse> UpdateAsync(
        Guid id,
        UpdateActualVolumeRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ActualVolumeDetailResponse> ReconcileAsync(
        Guid id,
        ActualVolumeTransitionRequest? request,
        CancellationToken cancellationToken = default);

    Task<ActualVolumeDetailResponse> ReopenDraftAsync(
        Guid id,
        ReopenActualVolumeDraftRequest? request,
        CancellationToken cancellationToken = default);

    Task<ActualVolumeDetailResponse> LockAsync(
        Guid id,
        ActualVolumeTransitionRequest? request,
        CancellationToken cancellationToken = default);

    Task<ActualVolumeDetailResponse> UnlockAsync(
        Guid id,
        UnlockActualVolumeRequest? request,
        CancellationToken cancellationToken = default);
}
