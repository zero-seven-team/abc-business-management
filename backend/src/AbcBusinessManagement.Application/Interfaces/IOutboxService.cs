using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Domain.Entities;

namespace AbcBusinessManagement.Application.Interfaces;

public interface IOutboxService
{
    OutboxEvent Enqueue(OutboxEventInput input);
}
