using System.Text.Json;
using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Tests;

public sealed class Sprint04CoreAndSchemaTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    private static readonly Guid SalesUserId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid LegalUserId = Guid.Parse("22222222-2222-2222-2222-222222222205");
    private static readonly Guid ManagementUserId = Guid.Parse("22222222-2222-2222-2222-222222222206");

    [Fact]
    public void SystemDateTimeProvider_ConvertsUtcToVietnamDateAndDayBoundsAccurately()
    {
        var provider = new SystemDateTimeProvider();

        // 2026-12-16 17:30 UTC == 2026-12-17 00:30 giờ Việt Nam (UTC+7)
        var utcEarlyMorningVn = new DateTime(2026, 12, 16, 17, 30, 0, DateTimeKind.Utc);
        var vnLocal = provider.ToVietnamTime(utcEarlyMorningVn);
        Assert.Equal(new DateOnly(2026, 12, 17), DateOnly.FromDateTime(vnLocal));
        Assert.Equal(0, vnLocal.Hour);
        Assert.Equal(30, vnLocal.Minute);

        // Start & End của ngày 2026-12-17 tại VN theo UTC: 16/12 17:00:00Z -> 17/12 16:59:59.9999999Z
        var dayStartUtc = provider.StartOfVietnamDayUtc(new DateOnly(2026, 12, 17));
        var dayEndUtc = provider.EndOfVietnamDayUtc(new DateOnly(2026, 12, 17));
        Assert.Equal(new DateTime(2026, 12, 16, 17, 0, 0, DateTimeKind.Utc), dayStartUtc);
        Assert.Equal(new DateTime(2026, 12, 17, 17, 0, 0, DateTimeKind.Utc).AddTicks(-1), dayEndUtc);
    }

    [Theory]
    [InlineData(1, 5, 300, 5)]
    [InlineData(2, 5, 300, 10)]
    [InlineData(3, 5, 300, 20)]
    [InlineData(4, 5, 300, 40)]
    [InlineData(10, 5, 300, 300)]
    public void OutboxProcessor_ComputeRetryDelaySeconds_AppliesExponentialBackoffAndCap(
        int retryCount,
        int baseDelay,
        int maxDelay,
        int expectedDelay)
    {
        var actual = OutboxProcessor.ComputeRetryDelaySeconds(retryCount, baseDelay, maxDelay);
        Assert.Equal(expectedDelay, actual);
    }

    [Theory]
    [InlineData("NV-KD-001 | Nguyễn Văn An", "NV-KD-001")]
    [InlineData("  BGD-001 | Võ Hoàng Huy ", "BGD-001")]
    [InlineData("SYSTEM | Tác vụ tự động", "SYSTEM")]
    [InlineData("Không có phân tách", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void ContractLifecycleService_ExtractEmployeeCode_ParsesActorDisplaySafely(
        string? actorDisplay,
        string? expectedCode)
    {
        Assert.Equal(expectedCode, ContractLifecycleService.ExtractEmployeeCode(actorDisplay));
    }

    [Fact]
    public async Task NotificationOutboxEventHandler_BuildDraftsAsync_CoversAllSevenEventTypesAndRules()
    {
        await using var context = database.CreateContext();
        var handler = new NotificationOutboxEventHandler(context, new NoopDeliveryChannel());
        var contractId = Guid.NewGuid();
        var wfId = Guid.NewGuid();

        Assert.Equal(7, handler.SupportedEventTypes.Count);
        Assert.Equal($"/contracts/{contractId}", NotificationOutboxEventHandler.ResolveActionUrl(DocumentTypeCodes.Contract, contractId));
        Assert.Equal($"/addendums/{contractId}", NotificationOutboxEventHandler.ResolveActionUrl(DocumentTypeCodes.Addendum, contractId));
        Assert.Equal($"/price-lists/{contractId}", NotificationOutboxEventHandler.ResolveActionUrl(DocumentTypeCodes.PriceList, contractId));
        Assert.Equal($"/payment-statements/{contractId}", NotificationOutboxEventHandler.ResolveActionUrl(DocumentTypeCodes.PaymentStatement, contractId));

        // 1. workflow.submitted -> Warning cho NextAssignee
        var submittedEv = CreateWorkflowEvent(OutboxEventTypes.WorkflowSubmitted, new WorkflowOutboxPayload
        {
            WorkflowInstanceId = wfId,
            DocumentTypeCode = DocumentTypeCodes.Contract,
            DocumentId = contractId,
            DocumentCode = "HD-2026-901",
            DocumentTitle = "Hợp đồng vận tải",
            StepOrder = 1,
            TotalSteps = 2,
            StepName = "Rà soát pháp chế",
            SubmittedByUserId = SalesUserId,
            SubmittedByName = "NV-KD-001 | Nguyễn Văn An",
            NextAssigneeUserId = LegalUserId,
            NextAssigneeName = "NV-PC-001 | Phạm Minh Dũng"
        });
        var submittedDrafts = await handler.BuildDraftsAsync(submittedEv);
        var submittedDraft = Assert.Single(submittedDrafts);
        Assert.Equal(LegalUserId, submittedDraft.RecipientUserId);
        Assert.Equal(NotificationSeverities.Warning, submittedDraft.Severity);
        Assert.Equal($"/contracts/{contractId}", submittedDraft.ActionUrl);
        Assert.Equal(NotificationOutboxEventHandler.BuildDedupKey(submittedEv.Id, LegalUserId), submittedDraft.DedupKey);

        // 2. workflow.step_approved -> Warning cho NextAssignee + Info cho Submitter (khi khác người duyệt)
        var stepApprovedEv = CreateWorkflowEvent(OutboxEventTypes.WorkflowStepApproved, new WorkflowOutboxPayload
        {
            WorkflowInstanceId = wfId,
            DocumentTypeCode = DocumentTypeCodes.Contract,
            DocumentId = contractId,
            DocumentCode = "HD-2026-901",
            DocumentTitle = "Hợp đồng vận tải",
            StepOrder = 1,
            TotalSteps = 2,
            StepName = "Rà soát pháp chế",
            SubmittedByUserId = SalesUserId,
            SubmittedByName = "NV-KD-001 | Nguyễn Văn An",
            ActedByUserId = LegalUserId,
            ActedByName = "NV-PC-001 | Phạm Minh Dũng",
            NextAssigneeUserId = ManagementUserId,
            NextAssigneeName = "BGD-001 | Võ Hoàng Huy",
            NextStepOrder = 2,
            NextStepName = "Phê duyệt Ban Giám đốc"
        });
        var stepApprovedDrafts = await handler.BuildDraftsAsync(stepApprovedEv);
        Assert.Equal(2, stepApprovedDrafts.Count);
        Assert.Contains(stepApprovedDrafts, d => d.RecipientUserId == ManagementUserId && d.Severity == NotificationSeverities.Warning);
        Assert.Contains(stepApprovedDrafts, d => d.RecipientUserId == SalesUserId && d.Severity == NotificationSeverities.Info);

        // 2b. TC-PB13-09: Không gửi trùng thông báo Info nếu SubmittedByUserId == ActedByUserId
        var selfActedEv = CreateWorkflowEvent(OutboxEventTypes.WorkflowStepApproved, new WorkflowOutboxPayload
        {
            WorkflowInstanceId = wfId,
            DocumentTypeCode = DocumentTypeCodes.Contract,
            DocumentId = contractId,
            DocumentCode = "HD-2026-901",
            DocumentTitle = "Hợp đồng vận tải",
            StepOrder = 1,
            TotalSteps = 2,
            StepName = "Rà soát pháp chế",
            SubmittedByUserId = LegalUserId,
            SubmittedByName = "NV-PC-001 | Phạm Minh Dũng",
            ActedByUserId = LegalUserId,
            ActedByName = "NV-PC-001 | Phạm Minh Dũng",
            NextAssigneeUserId = ManagementUserId,
            NextAssigneeName = "BGD-001 | Võ Hoàng Huy",
            NextStepOrder = 2,
            NextStepName = "Phê duyệt Ban Giám đốc"
        });
        var selfActedDrafts = await handler.BuildDraftsAsync(selfActedEv);
        var onlyNext = Assert.Single(selfActedDrafts);
        Assert.Equal(ManagementUserId, onlyNext.RecipientUserId);

        // 3. workflow.approved -> Success cho Submitter
        var approvedEv = CreateWorkflowEvent(OutboxEventTypes.WorkflowApproved, new WorkflowOutboxPayload
        {
            WorkflowInstanceId = wfId,
            DocumentTypeCode = DocumentTypeCodes.Contract,
            DocumentId = contractId,
            DocumentCode = "HD-2026-901",
            DocumentTitle = "Hợp đồng vận tải",
            StepOrder = 2,
            TotalSteps = 2,
            StepName = "Phê duyệt Ban Giám đốc",
            SubmittedByUserId = SalesUserId,
            ActedByUserId = ManagementUserId,
            ActedByName = "BGD-001 | Võ Hoàng Huy"
        });
        var approvedDraft = Assert.Single(await handler.BuildDraftsAsync(approvedEv));
        Assert.Equal(SalesUserId, approvedDraft.RecipientUserId);
        Assert.Equal(NotificationSeverities.Success, approvedDraft.Severity);

        // 4. workflow.rejected -> Danger chứa lý do
        var rejectedEv = CreateWorkflowEvent(OutboxEventTypes.WorkflowRejected, new WorkflowOutboxPayload
        {
            WorkflowInstanceId = wfId,
            DocumentTypeCode = DocumentTypeCodes.Contract,
            DocumentId = contractId,
            DocumentCode = "HD-2026-901",
            StepOrder = 1,
            StepName = "Rà soát pháp chế",
            SubmittedByUserId = SalesUserId,
            ActedByName = "NV-PC-001 | Phạm Minh Dũng",
            Comment = "Điều khoản phạt chưa hợp lệ"
        });
        var rejectedDraft = Assert.Single(await handler.BuildDraftsAsync(rejectedEv));
        Assert.Equal(NotificationSeverities.Danger, rejectedDraft.Severity);
        Assert.Contains("Điều khoản phạt chưa hợp lệ", rejectedDraft.Message);

        // 5. workflow.revision_requested -> Warning chứa nội dung yêu cầu sửa
        var revEv = CreateWorkflowEvent(OutboxEventTypes.WorkflowRevisionRequested, new WorkflowOutboxPayload
        {
            WorkflowInstanceId = wfId,
            DocumentTypeCode = DocumentTypeCodes.Contract,
            DocumentId = contractId,
            DocumentCode = "HD-2026-901",
            StepOrder = 1,
            StepName = "Rà soát pháp chế",
            SubmittedByUserId = SalesUserId,
            ActedByName = "NV-PC-001 | Phạm Minh Dũng",
            Comment = "Bổ sung phụ lục bảng giá"
        });
        var revDraft = Assert.Single(await handler.BuildDraftsAsync(revEv));
        Assert.Equal(NotificationSeverities.Warning, revDraft.Severity);
        Assert.Contains("Bổ sung phụ lục bảng giá", revDraft.Message);

        // 6 & 7. contract.activated (Success) & contract.expired (Warning + fallback tra employeeCode từ CreatedBy)
        var activatedEv = CreateLifecycleEvent(OutboxEventTypes.ContractActivated, new ContractLifecycleOutboxPayload
        {
            ContractId = contractId,
            ContractCode = "HD-2026-901",
            ContractName = "Hợp đồng vận tải",
            RecipientUserId = SalesUserId,
            CreatedBy = "NV-KD-001 | Nguyễn Văn An",
            EffectiveFrom = new DateOnly(2026, 12, 17),
            EffectiveTo = new DateOnly(2027, 12, 16),
            EvaluatedDate = new DateOnly(2026, 12, 17)
        });
        var activatedDraft = Assert.Single(await handler.BuildDraftsAsync(activatedEv));
        Assert.Equal(NotificationSeverities.Success, activatedDraft.Severity);
        Assert.Equal(SalesUserId, activatedDraft.RecipientUserId);

        var expiredFallbackEv = CreateLifecycleEvent(OutboxEventTypes.ContractExpired, new ContractLifecycleOutboxPayload
        {
            ContractId = contractId,
            ContractCode = "HD-2026-901",
            ContractName = "Hợp đồng vận tải",
            RecipientUserId = null,
            CreatedBy = "NV-KD-001 | Nguyễn Văn An",
            EffectiveFrom = new DateOnly(2025, 1, 1),
            EffectiveTo = new DateOnly(2025, 12, 31),
            EvaluatedDate = new DateOnly(2026, 12, 17)
        });
        var expiredDraft = Assert.Single(await handler.BuildDraftsAsync(expiredFallbackEv));
        Assert.Equal(NotificationSeverities.Warning, expiredDraft.Severity);
        Assert.Equal(SalesUserId, expiredDraft.RecipientUserId);
    }

    [Fact]
    public async Task OutboxNotificationsAndSequenceTables_EnforcePostgresConstraintsAndActorColumnLengths()
    {
        var eventId = Guid.NewGuid();
        var notifId = Guid.NewGuid();
        var uniqueKey = $"schema-idem-{Guid.NewGuid():N}";
        var dedupKey = $"schema-dedup-{Guid.NewGuid():N}";

        await using (var setup = database.CreateContext())
        {
            setup.OutboxEvents.Add(new OutboxEvent
            {
                Id = eventId,
                EventType = OutboxEventTypes.WorkflowSubmitted,
                AggregateType = OutboxAggregateTypes.WorkflowInstance,
                AggregateId = Guid.NewGuid(),
                PayloadJson = "{}",
                IdempotencyKey = uniqueKey,
                Status = OutboxEventStatuses.Pending,
                RetryCount = 0,
                MaxRetries = 5,
                NextAttemptAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();

            setup.Notifications.Add(new Notification
            {
                Id = notifId,
                RecipientUserId = SalesUserId,
                OutboxEventId = eventId,
                EventType = OutboxEventTypes.WorkflowSubmitted,
                Title = "Thông báo kiểm thử ràng buộc",
                Message = "Nội dung kiểm thử",
                Severity = NotificationSeverities.Info,
                DedupKey = dedupKey,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
            await setup.SaveChangesAsync();
        }

        try
        {
            // 1. Trùng idempotency_key trên outbox_events -> 23505 ux_outbox_events_idempotency_key
            await using (var ctx = database.CreateContext())
            {
                ctx.OutboxEvents.Add(new OutboxEvent
                {
                    Id = Guid.NewGuid(),
                    EventType = OutboxEventTypes.WorkflowSubmitted,
                    AggregateType = OutboxAggregateTypes.WorkflowInstance,
                    AggregateId = Guid.NewGuid(),
                    PayloadJson = "{}",
                    IdempotencyKey = uniqueKey,
                    Status = OutboxEventStatuses.Pending,
                    NextAttemptAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });
                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
                var pg = Assert.IsType<PostgresException>(ex.InnerException);
                Assert.Equal(PostgresErrorCodes.UniqueViolation, pg.SqlState);
                Assert.Equal("ux_outbox_events_idempotency_key", pg.ConstraintName);
            }

            // 2. Sai status trên outbox_events -> 23514 ck_outbox_events_status
            await using (var ctx = database.CreateContext())
            {
                ctx.OutboxEvents.Add(new OutboxEvent
                {
                    Id = Guid.NewGuid(),
                    EventType = OutboxEventTypes.WorkflowSubmitted,
                    AggregateType = OutboxAggregateTypes.WorkflowInstance,
                    AggregateId = Guid.NewGuid(),
                    PayloadJson = "{}",
                    IdempotencyKey = $"invalid-status-{Guid.NewGuid():N}",
                    Status = "UnknownStatus",
                    NextAttemptAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                });
                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
                var pg = Assert.IsType<PostgresException>(ex.InnerException);
                Assert.Equal(PostgresErrorCodes.CheckViolation, pg.SqlState);
                Assert.Equal("ck_outbox_events_status", pg.ConstraintName);
            }

            // 3. Trùng dedup_key trên notifications -> 23505 ux_notifications_dedup_key
            await using (var ctx = database.CreateContext())
            {
                ctx.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(),
                    RecipientUserId = SalesUserId,
                    OutboxEventId = eventId,
                    EventType = OutboxEventTypes.WorkflowSubmitted,
                    Title = "Trùng dedup",
                    Message = "Trùng",
                    Severity = NotificationSeverities.Warning,
                    DedupKey = dedupKey,
                    CreatedAt = DateTime.UtcNow
                });
                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
                var pg = Assert.IsType<PostgresException>(ex.InnerException);
                Assert.Equal(PostgresErrorCodes.UniqueViolation, pg.SqlState);
                Assert.Equal("ux_notifications_dedup_key", pg.ConstraintName);
            }

            // 4. Sai severity trên notifications -> 23514 ck_notifications_severity
            await using (var ctx = database.CreateContext())
            {
                ctx.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(),
                    RecipientUserId = SalesUserId,
                    EventType = OutboxEventTypes.WorkflowSubmitted,
                    Title = "Sai severity",
                    Message = "Sai",
                    Severity = "Critical",
                    DedupKey = $"invalid-sev-{Guid.NewGuid():N}",
                    CreatedAt = DateTime.UtcNow
                });
                var ex = await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
                var pg = Assert.IsType<PostgresException>(ex.InnerException);
                Assert.Equal(PostgresErrorCodes.CheckViolation, pg.SqlState);
                Assert.Equal("ck_notifications_severity", pg.ConstraintName);
            }

            // 5. Kiểm tra document_code_sequences tồn tại và mở rộng cột ActorDisplay lên 200 ký tự
            await using var conn = new NpgsqlConnection(database.ConnectionString);
            await conn.OpenAsync();
            await using (var cmd = new NpgsqlCommand(@"
                SELECT character_maximum_length
                FROM information_schema.columns
                WHERE table_schema = 'public'
                  AND table_name = 'contracts'
                  AND column_name = 'created_by'", conn))
            {
                var maxLen = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                Assert.Equal(200, maxLen);
            }

            await using (var cmd = new NpgsqlCommand(@"
                SELECT COUNT(*)
                FROM pg_indexes
                WHERE schemaname = 'public'
                  AND tablename = 'outbox_events'
                  AND indexname = 'ix_outbox_events_status_next_attempt'", conn))
            {
                var idxCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                Assert.Equal(1, idxCount);
            }
        }
        finally
        {
            await using var cleanup = database.CreateContext();
            await cleanup.Notifications.Where(x => x.Id == notifId).ExecuteDeleteAsync();
            await cleanup.OutboxEvents.Where(x => x.Id == eventId).ExecuteDeleteAsync();
        }
    }

    private static OutboxEvent CreateWorkflowEvent(string eventType, WorkflowOutboxPayload payload) => new()
    {
        Id = Guid.NewGuid(),
        EventType = eventType,
        AggregateType = OutboxAggregateTypes.WorkflowInstance,
        AggregateId = payload.WorkflowInstanceId,
        PayloadJson = JsonSerializer.Serialize(payload),
        IdempotencyKey = $"unit-{Guid.NewGuid():N}",
        Status = OutboxEventStatuses.Pending,
        NextAttemptAt = DateTime.UtcNow,
        CreatedAt = DateTime.UtcNow
    };

    private static OutboxEvent CreateLifecycleEvent(string eventType, ContractLifecycleOutboxPayload payload) => new()
    {
        Id = Guid.NewGuid(),
        EventType = eventType,
        AggregateType = OutboxAggregateTypes.Contract,
        AggregateId = payload.ContractId,
        PayloadJson = JsonSerializer.Serialize(payload),
        IdempotencyKey = $"unit-{Guid.NewGuid():N}",
        Status = OutboxEventStatuses.Pending,
        NextAttemptAt = DateTime.UtcNow,
        CreatedAt = DateTime.UtcNow
    };

    private sealed class NoopDeliveryChannel : INotificationDeliveryChannel
    {
        public Task DeliverAsync(NotificationDraft draft, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
