using AbcBusinessManagement.Domain.Entities;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IOutboxEventHandler
{
    IReadOnlyCollection<string> SupportedEventTypes { get; }

    Task HandleAsync(OutboxEvent outboxEvent, CancellationToken cancellationToken = default);
}
