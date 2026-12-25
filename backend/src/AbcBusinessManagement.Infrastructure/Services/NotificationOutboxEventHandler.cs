using System.Text.Json;
using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class NotificationOutboxEventHandler(
    ApplicationDbContext dbContext,
    INotificationDeliveryChannel deliveryChannel) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly IReadOnlyList<string> NotificationSupportedEventTypes =
    [
        OutboxEventTypes.WorkflowSubmitted,
        OutboxEventTypes.WorkflowStepApproved,
        OutboxEventTypes.WorkflowApproved,
        OutboxEventTypes.WorkflowRejected,
        OutboxEventTypes.WorkflowRevisionRequested,
        OutboxEventTypes.ContractActivated,
        OutboxEventTypes.ContractExpired
    ];

    public IReadOnlyCollection<string> SupportedEventTypes => NotificationSupportedEventTypes;

    public async Task HandleAsync(OutboxEvent outboxEvent, CancellationToken cancellationToken = default)
    {
        var drafts = await BuildDraftsAsync(outboxEvent, cancellationToken);
        foreach (var draft in drafts)
        {
            await deliveryChannel.DeliverAsync(draft, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<NotificationDraft>> BuildDraftsAsync(
        OutboxEvent outboxEvent,
        CancellationToken cancellationToken = default)
    {
        return outboxEvent.EventType switch
        {
            OutboxEventTypes.WorkflowSubmitted => BuildWorkflowSubmittedDrafts(outboxEvent),
            OutboxEventTypes.WorkflowStepApproved => BuildWorkflowStepApprovedDrafts(outboxEvent),
            OutboxEventTypes.WorkflowApproved => BuildWorkflowApprovedDrafts(outboxEvent),
            OutboxEventTypes.WorkflowRejected => BuildWorkflowRejectedDrafts(outboxEvent),
            OutboxEventTypes.WorkflowRevisionRequested => BuildWorkflowRevisionRequestedDrafts(outboxEvent),
            OutboxEventTypes.ContractActivated => await BuildContractLifecycleDraftsAsync(outboxEvent, isActivated: true, cancellationToken),
            OutboxEventTypes.ContractExpired => await BuildContractLifecycleDraftsAsync(outboxEvent, isActivated: false, cancellationToken),
            _ => []
        };
    }

    private static List<NotificationDraft> BuildWorkflowSubmittedDrafts(OutboxEvent outboxEvent)
    {
        var payload = Deserialize<WorkflowOutboxPayload>(outboxEvent.PayloadJson);
        if (payload?.NextAssigneeUserId is null)
        {
            return [];
        }

        return
        [
            CreateWorkflowDraft(
                outboxEvent,
                payload,
                payload.NextAssigneeUserId.Value,
                NotificationSeverities.Warning,
                $"Hồ sơ {payload.DocumentCode} cần bạn phê duyệt",
                $"{payload.SubmittedByName} đã gửi duyệt hồ sơ {payload.DocumentCode} ({payload.DocumentTitle}) tại Bước {payload.StepOrder} ({payload.StepName}).")
        ];
    }

    private static List<NotificationDraft> BuildWorkflowStepApprovedDrafts(OutboxEvent outboxEvent)
    {
        var payload = Deserialize<WorkflowOutboxPayload>(outboxEvent.PayloadJson);
        if (payload is null)
        {
            return [];
        }

        var list = new List<NotificationDraft>(2);

        if (payload.NextAssigneeUserId.HasValue)
        {
            list.Add(CreateWorkflowDraft(
                outboxEvent,
                payload,
                payload.NextAssigneeUserId.Value,
                NotificationSeverities.Warning,
                $"Hồ sơ {payload.DocumentCode} đến lượt bạn phê duyệt",
                $"Bước {payload.StepOrder} ({payload.StepName}) đã được duyệt; hồ sơ đang chờ bạn xử lý tại Bước {payload.NextStepOrder} ({payload.NextStepName})."));
        }

        if (payload.SubmittedByUserId != Guid.Empty &&
            payload.SubmittedByUserId != payload.ActedByUserId &&
            payload.SubmittedByUserId != payload.NextAssigneeUserId)
        {
            var nextHolder = string.IsNullOrWhiteSpace(payload.NextAssigneeName)
                ? $"Bước {payload.NextStepOrder}"
                : payload.NextAssigneeName;

            list.Add(CreateWorkflowDraft(
                outboxEvent,
                payload,
                payload.SubmittedByUserId,
                NotificationSeverities.Info,
                $"Hồ sơ {payload.DocumentCode} đã được duyệt Bước {payload.StepOrder}",
                $"{payload.ActedByName} đã phê duyệt Bước {payload.StepOrder} ({payload.StepName}), chuyển tiếp tới {nextHolder}."));
        }

        return list;
    }

    private static List<NotificationDraft> BuildWorkflowApprovedDrafts(OutboxEvent outboxEvent)
    {
        var payload = Deserialize<WorkflowOutboxPayload>(outboxEvent.PayloadJson);
        if (payload is null || payload.SubmittedByUserId == Guid.Empty)
        {
            return [];
        }

        return
        [
            CreateWorkflowDraft(
                outboxEvent,
                payload,
                payload.SubmittedByUserId,
                NotificationSeverities.Success,
                $"Hồ sơ {payload.DocumentCode} đã được phê duyệt hoàn tất",
                $"{payload.ActedByName} đã phê duyệt bước cuối cùng ({payload.StepName}). Hồ sơ đã hoàn tất phê duyệt nội bộ.")
        ];
    }

    private static List<NotificationDraft> BuildWorkflowRejectedDrafts(OutboxEvent outboxEvent)
    {
        var payload = Deserialize<WorkflowOutboxPayload>(outboxEvent.PayloadJson);
        if (payload is null || payload.SubmittedByUserId == Guid.Empty)
        {
            return [];
        }

        var reason = string.IsNullOrWhiteSpace(payload.Comment) ? "Không có ghi chú thêm" : payload.Comment.Trim();
        return
        [
            CreateWorkflowDraft(
                outboxEvent,
                payload,
                payload.SubmittedByUserId,
                NotificationSeverities.Danger,
                $"Hồ sơ {payload.DocumentCode} đã bị từ chối",
                $"{payload.ActedByName} đã từ chối tại Bước {payload.StepOrder} ({payload.StepName}). Lý do: {reason}.")
        ];
    }

    private static List<NotificationDraft> BuildWorkflowRevisionRequestedDrafts(OutboxEvent outboxEvent)
    {
        var payload = Deserialize<WorkflowOutboxPayload>(outboxEvent.PayloadJson);
        if (payload is null || payload.SubmittedByUserId == Guid.Empty)
        {
            return [];
        }

        var reason = string.IsNullOrWhiteSpace(payload.Comment) ? "Vui lòng kiểm tra và cập nhật lại hồ sơ" : payload.Comment.Trim();
        return
        [
            CreateWorkflowDraft(
                outboxEvent,
                payload,
                payload.SubmittedByUserId,
                NotificationSeverities.Warning,
                $"Hồ sơ {payload.DocumentCode} yêu cầu chỉnh sửa",
                $"{payload.ActedByName} yêu cầu chỉnh sửa tại Bước {payload.StepOrder} ({payload.StepName}). Nội dung: {reason}.")
        ];
    }

    private async Task<List<NotificationDraft>> BuildContractLifecycleDraftsAsync(
        OutboxEvent outboxEvent,
        bool isActivated,
        CancellationToken cancellationToken)
    {
        var payload = Deserialize<ContractLifecycleOutboxPayload>(outboxEvent.PayloadJson);
        if (payload is null)
        {
            return [];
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
            return [];
        }

        var title = isActivated
            ? $"Hợp đồng {payload.ContractCode} đã có hiệu lực"
            : $"Hợp đồng {payload.ContractCode} đã hết hiệu lực";

        var message = isActivated
            ? $"Hợp đồng {payload.ContractCode} ({payload.ContractName}) đã tự động chuyển sang trạng thái Đang hiệu lực từ ngày {payload.EffectiveFrom:dd/MM/yyyy}."
            : $"Hợp đồng {payload.ContractCode} ({payload.ContractName}) đã tự động chuyển sang trạng thái Hết hạn sau ngày {payload.EffectiveTo:dd/MM/yyyy}.";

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
                EntityType = AuditActionConstants.EntityTypes.Contract,
                EntityId = payload.ContractId,
                EntityCode = payload.ContractCode,
                ActionUrl = ResolveActionUrl(DocumentTypeCodes.Contract, payload.ContractId),
                DedupKey = BuildDedupKey(outboxEvent.Id, recipientUserId.Value)
            }
        ];
    }

    private static NotificationDraft CreateWorkflowDraft(
        OutboxEvent outboxEvent,
        WorkflowOutboxPayload payload,
        Guid recipientUserId,
        string severity,
        string title,
        string message) =>
        new()
        {
            RecipientUserId = recipientUserId,
            OutboxEventId = outboxEvent.Id,
            EventType = outboxEvent.EventType,
            Title = title,
            Message = message,
            Severity = severity,
            EntityType = ResolveAuditEntityType(payload.DocumentTypeCode),
            EntityId = payload.DocumentId,
            EntityCode = payload.DocumentCode,
            ActionUrl = ResolveActionUrl(payload.DocumentTypeCode, payload.DocumentId),
            DedupKey = BuildDedupKey(outboxEvent.Id, recipientUserId)
        };

    public static string BuildDedupKey(Guid outboxEventId, Guid recipientUserId) =>
        $"{outboxEventId:N}:{recipientUserId:N}";

    public static string ResolveActionUrl(string documentTypeCode, Guid documentId) =>
        documentTypeCode.Trim().ToUpperInvariant() switch
        {
            DocumentTypeCodes.Contract => $"/contracts/{documentId}",
            DocumentTypeCodes.Addendum => $"/addendums/{documentId}",
            DocumentTypeCodes.PriceList => $"/price-lists/{documentId}",
            DocumentTypeCodes.PaymentStatement => $"/payment-statements/{documentId}",
            _ => $"/contracts/{documentId}"
        };

    private static string ResolveAuditEntityType(string documentTypeCode) =>
        documentTypeCode.Trim().ToUpperInvariant() switch
        {
            DocumentTypeCodes.Contract => AuditActionConstants.EntityTypes.Contract,
            DocumentTypeCodes.PriceList => "PriceList",
            DocumentTypeCodes.PaymentStatement => "PaymentStatement",
            DocumentTypeCodes.Addendum => "Addendum",
            _ => documentTypeCode.Trim()
        };

    private static T? Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, SerializerOptions);
}
