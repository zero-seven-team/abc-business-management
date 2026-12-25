using System.Text.Json;
using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

/// <summary>
/// Trình xử lý thông báo độc lập cho 4 sự kiện vòng đời Bảng giá và cảnh báo sắp hết hạn đa chứng từ.
/// </summary>
public sealed class DocumentLifecycleNotificationOutboxEventHandler(
    ApplicationDbContext dbContext,
    INotificationDeliveryChannel deliveryChannel) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly IReadOnlyList<string> EventTypes =
    [
        OutboxEventTypes.PriceListActivated,
        OutboxEventTypes.PriceListExpired,
        OutboxEventTypes.ContractExpiringSoon,
        OutboxEventTypes.PriceListExpiringSoon
    ];

    public IReadOnlyCollection<string> SupportedEventTypes => EventTypes;

    public async Task HandleAsync(OutboxEvent outboxEvent, CancellationToken cancellationToken = default)
    {
        var drafts = outboxEvent.EventType switch
        {
            OutboxEventTypes.PriceListActivated => await BuildPriceListLifecycleDraftsAsync(outboxEvent, isActivated: true, cancellationToken),
            OutboxEventTypes.PriceListExpired => await BuildPriceListLifecycleDraftsAsync(outboxEvent, isActivated: false, cancellationToken),
            OutboxEventTypes.ContractExpiringSoon => await BuildExpiringSoonDraftsAsync(outboxEvent, isContract: true, cancellationToken),
            OutboxEventTypes.PriceListExpiringSoon => await BuildExpiringSoonDraftsAsync(outboxEvent, isContract: false, cancellationToken),
            _ => []
        };

        foreach (var draft in drafts)
        {
            await deliveryChannel.DeliverAsync(draft, cancellationToken);
        }
    }

    private async Task<List<NotificationDraft>> BuildPriceListLifecycleDraftsAsync(
        OutboxEvent outboxEvent,
        bool isActivated,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<PriceListLifecycleOutboxPayload>(
            outboxEvent.PayloadJson,
            SerializerOptions);

        if (payload is null)
        {
            return [];
        }

        var recipientUserId = await ResolvePrimaryRecipientAsync(
            payload.RecipientUserId,
            payload.CreatedBy,
            cancellationToken);

        if (!recipientUserId.HasValue)
        {
            return [];
        }

        var title = isActivated
            ? $"Bảng giá {payload.PriceListCode} đã có hiệu lực"
            : $"Bảng giá {payload.PriceListCode} đã hết hiệu lực";

        var message = isActivated
            ? $"Bảng giá {payload.PriceListCode} ({payload.PriceListName}) đã tự động chuyển sang trạng thái Đang hiệu lực từ ngày {payload.ValidFrom:dd/MM/yyyy}."
            : $"Bảng giá {payload.PriceListCode} ({payload.PriceListName}) đã tự động chuyển sang trạng thái Hết hiệu lực sau ngày {payload.ValidTo:dd/MM/yyyy}.";

        return
        [
            new NotificationDraft
            {
                RecipientUserId = recipientUserId.Value,
                OutboxEventId = outboxEvent.Id,
                EventType = outboxEvent.EventType,
                Title = title,
                Message = message,
                Severity = isActivated ? NotificationSeverities.Success : NotificationSeverities.Warning,
                EntityType = AuditActionConstants.EntityTypes.PriceList,
                EntityId = payload.PriceListId,
                EntityCode = payload.PriceListCode,
                ActionUrl = NotificationOutboxEventHandler.ResolveActionUrl(DocumentTypeCodes.PriceList, payload.PriceListId),
                DedupKey = NotificationOutboxEventHandler.BuildDedupKey(outboxEvent.Id, recipientUserId.Value)
            }
        ];
    }

    private async Task<List<NotificationDraft>> BuildExpiringSoonDraftsAsync(
        OutboxEvent outboxEvent,
        bool isContract,
        CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<DocumentExpiringSoonOutboxPayload>(
            outboxEvent.PayloadJson,
            SerializerOptions);

        if (payload is null)
        {
            return [];
        }

        var recipients = new HashSet<Guid>();

        var primaryRecipientId = await ResolvePrimaryRecipientAsync(
            payload.PrimaryRecipientUserId,
            payload.CreatedBy,
            cancellationToken);

        if (primaryRecipientId.HasValue)
        {
            recipients.Add(primaryRecipientId.Value);
        }

        var managementUserIds = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Role == RoleConstants.Management && u.Status == User.ActiveStatus)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        foreach (var managerId in managementUserIds)
        {
            recipients.Add(managerId);
        }

        if (recipients.Count == 0)
        {
            return [];
        }

        var documentLabel = isContract ? "Hợp đồng" : "Bảng giá";
        var entityType = isContract
            ? AuditActionConstants.EntityTypes.Contract
            : AuditActionConstants.EntityTypes.PriceList;
        var docTypeCode = isContract
            ? DocumentTypeCodes.Contract
            : DocumentTypeCodes.PriceList;

        var title = payload.DaysRemaining <= 0
            ? $"{documentLabel} {payload.DocumentCode} hết hiệu lực hôm nay"
            : $"{documentLabel} {payload.DocumentCode} sắp hết hạn (còn {payload.DaysRemaining} ngày)";

        var guidance = isContract
            ? "Vui lòng rà soát kế hoạch gia hạn hoặc thanh lý hợp đồng."
            : "Vui lòng chuẩn bị phiên bản bảng giá kế tiếp để không gián đoạn tính cước.";

        var message = $"{documentLabel} {payload.DocumentCode} ({payload.DocumentTitle}) sẽ hết hiệu lực vào ngày {payload.ExpiryDate:dd/MM/yyyy} (mốc cảnh báo {payload.ThresholdDays} ngày). {guidance}";

        var severity = string.IsNullOrWhiteSpace(payload.Severity)
            ? NotificationSeverities.Warning
            : payload.Severity;

        var actionUrl = NotificationOutboxEventHandler.ResolveActionUrl(docTypeCode, payload.DocumentId);

        return recipients
            .OrderBy(id => id)
            .Select(recipientId => new NotificationDraft
            {
                RecipientUserId = recipientId,
                OutboxEventId = outboxEvent.Id,
                EventType = outboxEvent.EventType,
                Title = title,
                Message = message,
                Severity = severity,
                EntityType = entityType,
                EntityId = payload.DocumentId,
                EntityCode = payload.DocumentCode,
                ActionUrl = actionUrl,
                DedupKey = NotificationOutboxEventHandler.BuildDedupKey(outboxEvent.Id, recipientId)
            })
            .ToList();
    }

    private async Task<Guid?> ResolvePrimaryRecipientAsync(
        Guid? explicitUserId,
        string? createdBy,
        CancellationToken cancellationToken)
    {
        if (explicitUserId.HasValue)
        {
            return explicitUserId.Value;
        }

        var employeeCode = ContractLifecycleService.ExtractEmployeeCode(createdBy);
        if (string.IsNullOrWhiteSpace(employeeCode))
        {
            return null;
        }

        return await dbContext.Users
            .AsNoTracking()
            .Where(u => u.EmployeeCode.ToUpper() == employeeCode.ToUpperInvariant())
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
