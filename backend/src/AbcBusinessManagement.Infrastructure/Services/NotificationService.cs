using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class NotificationService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ILogger<NotificationService> logger) : INotificationService
{
    public async Task<NotificationPagedResponse> GetMyNotificationsAsync(
        NotificationQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = RequireCurrentUserId();

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize
        };

        var userNotifications = dbContext.Notifications
            .AsNoTracking()
            .Where(x => x.RecipientUserId == currentUserId);

        var unreadCount = await userNotifications.CountAsync(x => !x.IsRead, cancellationToken);

        var filtered = query.UnreadOnly
            ? userNotifications.Where(x => !x.IsRead)
            : userNotifications;

        var totalItems = query.UnreadOnly
            ? unreadCount
            : await filtered.CountAsync(cancellationToken);

        var items = await filtered
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new NotificationResponse
            {
                Id = x.Id,
                EventType = x.EventType,
                Title = x.Title,
                Message = x.Message,
                Severity = x.Severity,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                EntityCode = x.EntityCode,
                ActionUrl = x.ActionUrl,
                IsRead = x.IsRead,
                ReadAt = x.ReadAt,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new NotificationPagedResponse
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            UnreadCount = unreadCount
        };
    }

    public async Task<UnreadCountResponse> GetUnreadCountAsync(
        CancellationToken cancellationToken = default)
    {
        var currentUserId = RequireCurrentUserId();
        var unreadCount = await dbContext.Notifications
            .AsNoTracking()
            .CountAsync(x => x.RecipientUserId == currentUserId && !x.IsRead, cancellationToken);

        return new UnreadCountResponse
        {
            UnreadCount = unreadCount
        };
    }

    public async Task<NotificationResponse> MarkAsReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = RequireCurrentUserId();

        // Lọc cứng theo RecipientUserId để chống IDOR: sai chủ sở hữu trả 404 NOTIFICATION_NOT_FOUND
        var notification = await dbContext.Notifications
            .FirstOrDefaultAsync(
                x => x.Id == notificationId && x.RecipientUserId == currentUserId,
                cancellationToken);

        if (notification is null)
        {
            throw new DomainException(
                "NOTIFICATION_NOT_FOUND",
                $"Không tìm thấy thông báo với mã định danh '{notificationId}'.");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = dateTimeProvider.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return MapResponse(notification);
    }

    public async Task<MarkAllReadResponse> MarkAllAsReadAsync(
        CancellationToken cancellationToken = default)
    {
        var currentUserId = RequireCurrentUserId();
        var nowUtc = dateTimeProvider.UtcNow;

        int markedCount;
        if (dbContext.Database.IsRelational())
        {
            markedCount = await dbContext.Notifications
                .Where(x => x.RecipientUserId == currentUserId && !x.IsRead)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.IsRead, true)
                        .SetProperty(x => x.ReadAt, nowUtc),
                    cancellationToken);
        }
        else
        {
            var unread = await dbContext.Notifications
                .Where(x => x.RecipientUserId == currentUserId && !x.IsRead)
                .ToListAsync(cancellationToken);

            foreach (var item in unread)
            {
                item.IsRead = true;
                item.ReadAt = nowUtc;
            }

            markedCount = unread.Count;
            if (markedCount > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        logger.LogInformation(
            "Marked {MarkedCount} notification(s) as read for user {UserId}",
            markedCount,
            currentUserId);

        return new MarkAllReadResponse
        {
            MarkedCount = markedCount,
            UnreadCount = 0
        };
    }

    private Guid RequireCurrentUserId()
    {
        if (!currentUserService.UserId.HasValue || currentUserService.UserId.Value == Guid.Empty)
        {
            throw new DomainException(
                "UNAUTHORIZED",
                "Không xác định được tài khoản đang đăng nhập.");
        }

        return currentUserService.UserId.Value;
    }

    private static NotificationResponse MapResponse(Notification notification) => new()
    {
        Id = notification.Id,
        EventType = notification.EventType,
        Title = notification.Title,
        Message = notification.Message,
        Severity = notification.Severity,
        EntityType = notification.EntityType,
        EntityId = notification.EntityId,
        EntityCode = notification.EntityCode,
        ActionUrl = notification.ActionUrl,
        IsRead = notification.IsRead,
        ReadAt = notification.ReadAt,
        CreatedAt = notification.CreatedAt
    };
}
