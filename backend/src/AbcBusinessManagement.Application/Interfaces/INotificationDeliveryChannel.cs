using AbcBusinessManagement.Application.DTOs.Notifications;

namespace AbcBusinessManagement.Application.Interfaces;

public interface INotificationDeliveryChannel
{
    Task DeliverAsync(NotificationDraft draft, CancellationToken cancellationToken = default);
}
