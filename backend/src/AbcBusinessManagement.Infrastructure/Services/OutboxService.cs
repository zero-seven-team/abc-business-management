using System.Text.Json;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Options;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class OutboxService(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    IOptions<BackgroundWorkersOptions> workerOptions) : IOutboxService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public OutboxEvent Enqueue(OutboxEventInput input)
    {
        var nowUtc = dateTimeProvider.UtcNow;
        var defaultMaxRetries = Math.Max(1, workerOptions.Value.OutboxDefaultMaxRetries);
        var maxRetries = input.MaxRetries.HasValue && input.MaxRetries.Value >= 1
            ? input.MaxRetries.Value
            : defaultMaxRetries;

        var outboxEvent = new OutboxEvent
        {
            Id = Guid.NewGuid(),
            EventType = input.EventType.Trim().ToLowerInvariant(),
            AggregateType = input.AggregateType.Trim(),
            AggregateId = input.AggregateId,
            PayloadJson = JsonSerializer.Serialize(input.Payload, SerializerOptions),
            IdempotencyKey = input.IdempotencyKey.Trim(),
            Status = OutboxEventStatuses.Pending,
            RetryCount = 0,
            MaxRetries = maxRetries,
            NextAttemptAt = nowUtc,
            LockedUntil = null,
            LastError = null,
            CreatedAt = nowUtc,
            ProcessedAt = null
        };

        dbContext.OutboxEvents.Add(outboxEvent);
        return outboxEvent;
    }
}
