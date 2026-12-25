using System.Text.Json;
using AbcBusinessManagement.Application.DTOs.ActualVolumes;
using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

/// <summary>
/// Trình xử lý thông báo độc lập cho sự kiện mở khóa kỳ sản lượng (tách riêng theo Open/Closed).
/// </summary>
public sealed class ActualVolumeNotificationOutboxEventHandler(
    ApplicationDbContext dbContext,
    INotificationDeliveryChannel deliveryChannel) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly IReadOnlyList<string> EventTypes =
    [
        OutboxEventTypes.ActualVolumeUnlocked
    ];

    public IReadOnlyCollection<string> SupportedEventTypes => EventTypes;

    public async Task HandleAsync(OutboxEvent outboxEvent, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Deserialize<ActualVolumeUnlockedOutboxPayload>(
            outboxEvent.PayloadJson,
            SerializerOptions);

        if (payload is null)
        {
            return;
        }

        var recipientUserId = payload.RecipientUserId;
        if (!recipientUserId.HasValue)
        {
            var employeeCode = ContractLifecycleService.ExtractEmployeeCode(payload.CreatedBy);
            if (!string.IsNullOrWhiteSpace(employeeCode))
            {
                recipientUserId = await dbContext.Users
                    .AsNoTracking()
                    .Where(u => u.EmployeeCode.ToUpper() == employeeCode.ToUpperInvariant())
                    .Select(u => (Guid?)u.Id)
                    .FirstOrDefaultAsync(cancellationToken);
            }
        }

        if (!recipientUserId.HasValue)
        {
            return;
        }

        var normalizedReason = payload.Reason.Trim().TrimEnd('.');
        var draft = new NotificationDraft
        {
            RecipientUserId = recipientUserId.Value,
            OutboxEventId = outboxEvent.Id,
            EventType = outboxEvent.EventType,
            Title = $"Kỳ sản lượng {payload.VolumeCode} đã được mở khóa",
            Message = $"{payload.UnlockedByName} đã mở khóa kỳ sản lượng {payload.BillingPeriod} của hợp đồng {payload.ContractCode} (lần {payload.UnlockCount}). Lý do: {normalizedReason}.",
            Severity = NotificationSeverities.Warning,
            EntityType = AuditActionConstants.EntityTypes.ActualVolume,
            EntityId = payload.ActualVolumeRecordId,
            EntityCode = payload.VolumeCode,
            ActionUrl = $"/actual-volumes/{payload.ActualVolumeRecordId}",
            DedupKey = NotificationOutboxEventHandler.BuildDedupKey(outboxEvent.Id, recipientUserId.Value)
        };

        await deliveryChannel.DeliverAsync(draft, cancellationToken);
    }
}
