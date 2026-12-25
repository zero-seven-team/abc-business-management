using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.PriceLists;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IPriceListService
{
    Task<PagedResult<PriceListSummaryResponse>> GetPriceListsAsync(
        PriceListQueryRequest query,
        CancellationToken cancellationToken = default);

    Task<PriceListDetailResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PriceListDetailResponse> CreateAsync(
        CreatePriceListRequest request,
        CancellationToken cancellationToken = default);

    Task<PriceListDetailResponse> UpdateAsync(
        Guid id,
        UpdatePriceListRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<SubmitPriceListResponse> SubmitAsync(
        Guid id,
        SubmitPriceListRequest? request,
        string? idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<PriceListDetailResponse> CreateNewVersionAsync(
        Guid id,
        CreatePriceListVersionRequest? request,
        CancellationToken cancellationToken = default);

    ServiceCatalogResponse GetServiceCatalog();
}
