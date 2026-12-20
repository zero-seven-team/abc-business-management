using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class OutboxAdminService(
    ApplicationDbContext dbContext,
    IOutboxProcessor outboxProcessor,
    IAuditLogService auditLogService,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ILogger<OutboxAdminService> logger) : IOutboxAdminService
{
    public async Task<OutboxEventPagedResponse> GetEventsAsync(
        OutboxEventQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize
        };

        var statusCounts = await dbContext.OutboxEvents
            .AsNoTracking()
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        int CountByStatus(string status) =>
            statusCounts.FirstOrDefault(x => string.Equals(x.Status, status, StringComparison.OrdinalIgnoreCase))?.Count ?? 0;

        var summary = new OutboxSummaryResponse
        {
            PendingCount = CountByStatus(OutboxEventStatuses.Pending),
            ProcessingCount = CountByStatus(OutboxEventStatuses.Processing),
            ProcessedCount = CountByStatus(OutboxEventStatuses.Processed),
            FailedCount = CountByStatus(OutboxEventStatuses.Failed)
        };

        var eventsQuery = dbContext.OutboxEvents.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var rawStatus = query.Status.Trim();
            var canonicalStatus = OutboxEventStatuses.All.FirstOrDefault(
                s => string.Equals(s, rawStatus, StringComparison.OrdinalIgnoreCase));

            eventsQuery = canonicalStatus is not null
                ? eventsQuery.Where(x => x.Status == canonicalStatus)
                : eventsQuery.Where(x => EF.Functions.ILike(x.Status, rawStatus));
        }

        if (!string.IsNullOrWhiteSpace(query.EventType))
        {
            var normalizedEventType = query.EventType.Trim().ToLowerInvariant();
            eventsQuery = eventsQuery.Where(x => x.EventType == normalizedEventType);
        }

        var totalItems = await eventsQuery.CountAsync(cancellationToken);

        var items = await eventsQuery
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new OutboxEventResponse
            {
                Id = x.Id,
                EventType = x.EventType,
                AggregateType = x.AggregateType,
                AggregateId = x.AggregateId,
                IdempotencyKey = x.IdempotencyKey,
                Status = x.Status,
                RetryCount = x.RetryCount,
                MaxRetries = x.MaxRetries,
                NextAttemptAt = x.NextAttemptAt,
                LockedUntil = x.LockedUntil,
                LastError = x.LastError,
                CreatedAt = x.CreatedAt,
                ProcessedAt = x.ProcessedAt
            })
            .ToListAsync(cancellationToken);

        return new OutboxEventPagedResponse
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            Summary = summary
        };
    }

    public async Task<OutboxEventResponse> RetryEventAsync(
        Guid eventId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM outbox_events WHERE id = {eventId} FOR UPDATE",
                cancellationToken);
        }

        var ev = await dbContext.OutboxEvents
            .FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);

        if (ev is null)
        {
            throw new DomainException(
                "OUTBOX_EVENT_NOT_FOUND",
                $"Không tìm thấy sự kiện hàng đợi với mã định danh '{eventId}'.");
        }

        var canRetry =
            string.Equals(ev.Status, OutboxEventStatuses.Failed, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(ev.Status, OutboxEventStatuses.Pending, StringComparison.OrdinalIgnoreCase);

        if (!canRetry)
        {
            throw new DomainException(
                "OUTBOX_EVENT_RETRY_FORBIDDEN",
                $"Không thể thử gửi lại sự kiện '{ev.EventType}' vì sự kiện đã xử lý hoàn tất hoặc đang trong tiến trình xử lý.");
        }

        var previousStatus = ev.Status;
        var previousRetryCount = ev.RetryCount;
        var previousError = ev.LastError;
        var nowUtc = dateTimeProvider.UtcNow;

        ev.Status = OutboxEventStatuses.Pending;
        ev.RetryCount = 0;
        ev.NextAttemptAt = nowUtc;
        ev.LockedUntil = null;
        ev.LastError = null;

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.OutboxEvent,
            EntityId = ev.Id,
            EntityCode = ev.EventType,
            Action = AuditActionConstants.Actions.RetryOutbox,
            PreviousStatus = previousStatus,
            NewStatus = ev.Status,
            OldValues = new
            {
                ev.Id,
                ev.EventType,
                ev.AggregateType,
                ev.AggregateId,
                Status = previousStatus,
                RetryCount = previousRetryCount,
                LastError = previousError
            },
            NewValues = new
            {
                ev.Id,
                ev.EventType,
                Status = ev.Status,
                ev.RetryCount,
                ev.NextAttemptAt
            },
            Note = $"Kích hoạt thử gửi lại sự kiện {ev.EventType} ({ev.Id})."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        logger.LogInformation(
            "Admin {Actor} reset outbox event {EventId} ({EventType}) from {PreviousStatus} to Pending",
            currentUserService.ActorDisplay,
            ev.Id,
            ev.EventType,
            previousStatus);

        return MapResponse(ev);
    }

    public async Task<OutboxProcessBatchResult> ProcessNowAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await outboxProcessor.ProcessPendingBatchAsync(cancellationToken);

        logger.LogInformation(
            "Admin {Actor} triggered outbox batch processing: claimed={Claimed}, processed={Processed}, retried={Retried}, failed={Failed}",
            currentUserService.ActorDisplay,
            result.ClaimedCount,
            result.ProcessedCount,
            result.RetriedCount,
            result.FailedCount);

        return result;
    }

    private static OutboxEventResponse MapResponse(OutboxEvent ev) => new()
    {
        Id = ev.Id,
        EventType = ev.EventType,
        AggregateType = ev.AggregateType,
        AggregateId = ev.AggregateId,
        IdempotencyKey = ev.IdempotencyKey,
        Status = ev.Status,
        RetryCount = ev.RetryCount,
        MaxRetries = ev.MaxRetries,
        NextAttemptAt = ev.NextAttemptAt,
        LockedUntil = ev.LockedUntil,
        LastError = ev.LastError,
        CreatedAt = ev.CreatedAt,
        ProcessedAt = ev.ProcessedAt
    };
}
