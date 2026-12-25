using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Options;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class OutboxProcessor(
    ApplicationDbContext dbContext,
    IEnumerable<IOutboxEventHandler> handlers,
    IDateTimeProvider dateTimeProvider,
    IOptions<BackgroundWorkersOptions> optionsAccessor,
    ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    private const int MaxErrorLength = 2000;

    public static int ComputeRetryDelaySeconds(int retryCount, int baseDelaySeconds = 5, int maxDelaySeconds = 300)
    {
        var safeBase = Math.Max(1, baseDelaySeconds);
        var safeMax = Math.Max(safeBase, maxDelaySeconds);
        var exponent = Math.Clamp(retryCount - 1, 0, 20);
        var computed = (long)safeBase * (1L << exponent);
        return (int)Math.Min(computed, safeMax);
    }

    public async Task<OutboxProcessBatchResult> ProcessPendingBatchAsync(CancellationToken cancellationToken = default)
    {
        var options = optionsAccessor.Value;
        var batchSize = Math.Clamp(options.OutboxBatchSize, 1, 200);
        var leaseSeconds = Math.Max(10, options.OutboxLeaseSeconds);
        var baseDelay = Math.Max(1, options.OutboxBaseRetryDelaySeconds);
        var maxDelay = Math.Max(baseDelay, options.OutboxMaxRetryDelaySeconds);
        var nowUtc = dateTimeProvider.UtcNow;

        // Cắt độ chính xác về mili-giây để so sánh quyền sở hữu lease ổn định sau khi đọc lại từ PostgreSQL timestamptz
        var rawLeaseUntil = nowUtc.AddSeconds(leaseSeconds);
        var leaseUntil = new DateTime(
            rawLeaseUntil.Ticks - (rawLeaseUntil.Ticks % TimeSpan.TicksPerMillisecond),
            DateTimeKind.Utc);

        List<OutboxEvent> claimedEvents;
        await using (var claimTx = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            claimedEvents = await dbContext.OutboxEvents
                .FromSqlInterpolated($@"
                    SELECT * FROM outbox_events
                    WHERE (status = {OutboxEventStatuses.Pending} AND next_attempt_at <= {nowUtc})
                       OR (status = {OutboxEventStatuses.Processing} AND locked_until IS NOT NULL AND locked_until <= {nowUtc})
                    ORDER BY next_attempt_at ASC, created_at ASC
                    LIMIT {batchSize}
                    FOR UPDATE SKIP LOCKED")
                .ToListAsync(cancellationToken);

            if (claimedEvents.Count == 0)
            {
                await claimTx.CommitAsync(cancellationToken);
                return new OutboxProcessBatchResult
                {
                    ClaimedCount = 0,
                    ProcessedCount = 0,
                    RetriedCount = 0,
                    FailedCount = 0,
                    ExecutedAtUtc = nowUtc
                };
            }

            foreach (var ev in claimedEvents)
            {
                ev.Status = OutboxEventStatuses.Processing;
                ev.LockedUntil = leaseUntil;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await claimTx.CommitAsync(cancellationToken);
        }

        // Tách snapshot ID/metadata để xử lý độc lập từng sự kiện
        var claimedIds = claimedEvents.Select(x => x.Id).ToList();
        dbContext.ChangeTracker.Clear();

        var processedCount = 0;
        var retriedCount = 0;
        var failedCount = 0;

        foreach (var eventId in claimedIds)
        {
            var outboxEvent = await dbContext.OutboxEvents
                .FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);

            if (!OwnsActiveLease(outboxEvent, leaseUntil))
            {
                continue;
            }

            var matchingHandlers = handlers
                .Where(h => h.SupportedEventTypes.Contains(outboxEvent!.EventType, StringComparer.OrdinalIgnoreCase))
                .ToList();

            try
            {
                if (matchingHandlers.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"Không tìm thấy trình xử lý (IOutboxEventHandler) nào đăng ký cho loại sự kiện '{outboxEvent!.EventType}'.");
                }

                foreach (var handler in matchingHandlers)
                {
                    await handler.HandleAsync(outboxEvent!, cancellationToken);
                }

                // Kiểm tra lại quyền sở hữu lease trước khi chốt Processed để tránh stale worker ghi đè
                dbContext.ChangeTracker.Clear();
                var eventToComplete = await dbContext.OutboxEvents
                    .FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);

                if (!OwnsActiveLease(eventToComplete, leaseUntil))
                {
                    logger.LogWarning(
                        "Skipped completing outbox event {EventId} because its lease was reclaimed by another worker",
                        eventId);
                    continue;
                }

                var completedAt = dateTimeProvider.UtcNow;
                eventToComplete!.Status = OutboxEventStatuses.Processed;
                eventToComplete.ProcessedAt = completedAt;
                eventToComplete.LockedUntil = null;
                eventToComplete.LastError = null;

                await dbContext.SaveChangesAsync(cancellationToken);
                processedCount++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(
                    ex,
                    "Failed processing outbox event {EventId} ({EventType}), retry {Retry}/{MaxRetries}",
                    outboxEvent!.Id,
                    outboxEvent.EventType,
                    outboxEvent.RetryCount + 1,
                    outboxEvent.MaxRetries);

                // Xóa ChangeTracker tránh thực thể lỗi của handler làm hỏng bước ghi trạng thái thất bại
                dbContext.ChangeTracker.Clear();

                var failedEvent = await dbContext.OutboxEvents
                    .FirstOrDefaultAsync(x => x.Id == eventId, cancellationToken);

                // Chỉ cập nhật thất bại nếu sự kiện vẫn thuộc lease hiện tại (tránh ghi đè sự kiện đã Processed bởi worker khác)
                if (!OwnsActiveLease(failedEvent, leaseUntil))
                {
                    logger.LogWarning(
                        "Skipped failing outbox event {EventId} because its status/lease already changed",
                        eventId);
                    continue;
                }

                var failureNow = dateTimeProvider.UtcNow;
                failedEvent!.RetryCount += 1;
                failedEvent.LockedUntil = null;
                failedEvent.LastError = TruncateError(ex.Message);

                if (failedEvent.RetryCount >= failedEvent.MaxRetries)
                {
                    failedEvent.Status = OutboxEventStatuses.Failed;
                    failedEvent.NextAttemptAt = failureNow;
                    failedCount++;
                }
                else
                {
                    var delaySeconds = ComputeRetryDelaySeconds(failedEvent.RetryCount, baseDelay, maxDelay);
                    failedEvent.Status = OutboxEventStatuses.Pending;
                    failedEvent.NextAttemptAt = failureNow.AddSeconds(delaySeconds);
                    retriedCount++;
                }

                await dbContext.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                dbContext.ChangeTracker.Clear();
            }
        }

        return new OutboxProcessBatchResult
        {
            ClaimedCount = claimedIds.Count,
            ProcessedCount = processedCount,
            RetriedCount = retriedCount,
            FailedCount = failedCount,
            ExecutedAtUtc = dateTimeProvider.UtcNow
        };
    }

    private static bool OwnsActiveLease(OutboxEvent? ev, DateTime expectedLeaseUntil) =>
        ev is not null &&
        string.Equals(ev.Status, OutboxEventStatuses.Processing, StringComparison.OrdinalIgnoreCase) &&
        ev.LockedUntil.HasValue &&
        Math.Abs((ev.LockedUntil.Value - expectedLeaseUntil).TotalMilliseconds) < 2;

    private static string TruncateError(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "Lỗi xử lý sự kiện không xác định.";
        }

        var trimmed = message.Trim();
        return trimmed.Length <= MaxErrorLength ? trimmed : trimmed[..MaxErrorLength];
    }
}
