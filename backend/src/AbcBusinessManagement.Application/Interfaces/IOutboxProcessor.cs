using AbcBusinessManagement.Application.DTOs.Outbox;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IOutboxProcessor
{
    Task<OutboxProcessBatchResult> ProcessPendingBatchAsync(CancellationToken cancellationToken = default);
}
