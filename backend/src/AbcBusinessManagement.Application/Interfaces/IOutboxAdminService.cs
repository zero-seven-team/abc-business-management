using AbcBusinessManagement.Application.DTOs.Outbox;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IOutboxAdminService
{
    Task<OutboxEventPagedResponse> GetEventsAsync(
        OutboxEventQueryRequest query,
        CancellationToken cancellationToken = default);

    Task<OutboxEventResponse> RetryEventAsync(
        Guid eventId,
        CancellationToken cancellationToken = default);

    Task<OutboxProcessBatchResult> ProcessNowAsync(
        CancellationToken cancellationToken = default);
}
