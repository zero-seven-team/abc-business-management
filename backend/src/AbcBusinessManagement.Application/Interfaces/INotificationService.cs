using AbcBusinessManagement.Application.DTOs.Notifications;

namespace AbcBusinessManagement.Application.Interfaces;

public interface INotificationService
{
    Task<NotificationPagedResponse> GetMyNotificationsAsync(
        NotificationQueryRequest query,
        CancellationToken cancellationToken = default);

    Task<UnreadCountResponse> GetUnreadCountAsync(
        CancellationToken cancellationToken = default);

    Task<NotificationResponse> MarkAsReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default);

    Task<MarkAllReadResponse> MarkAllAsReadAsync(
        CancellationToken cancellationToken = default);
}
