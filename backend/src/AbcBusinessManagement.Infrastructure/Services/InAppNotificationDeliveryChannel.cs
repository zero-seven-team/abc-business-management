using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class InAppNotificationDeliveryChannel(
    ApplicationDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : INotificationDeliveryChannel
{
    public async Task DeliverAsync(NotificationDraft draft, CancellationToken cancellationToken = default)
    {
        var exists = await dbContext.Notifications
            .AsNoTracking()
            .AnyAsync(x => x.DedupKey == draft.DedupKey, cancellationToken);

        if (exists)
        {
            return;
        }

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            RecipientUserId = draft.RecipientUserId,
            OutboxEventId = draft.OutboxEventId,
            EventType = draft.EventType,
            Title = draft.Title,
            Message = draft.Message,
            Severity = draft.Severity,
            EntityType = draft.EntityType,
            EntityId = draft.EntityId,
            EntityCode = draft.EntityCode,
            ActionUrl = draft.ActionUrl,
            DedupKey = draft.DedupKey,
            IsRead = false,
            ReadAt = null,
            CreatedAt = dateTimeProvider.UtcNow
        };

        dbContext.Notifications.Add(notification);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDedupUniqueViolation(ex))
        {
            dbContext.Entry(notification).State = EntityState.Detached;
        }
    }

    private static bool IsDedupUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException pg &&
        pg.SqlState == PostgresErrorCodes.UniqueViolation &&
        string.Equals(pg.ConstraintName, "ux_notifications_dedup_key", StringComparison.OrdinalIgnoreCase);
}
