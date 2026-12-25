using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Application.DTOs.Customers;
using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.DTOs.Users;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Options;
using AbcBusinessManagement.Infrastructure.Persistence;
using AbcBusinessManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AbcBusinessManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class Sprint04OutboxNotificationsLifecycleTests(ApiDatabaseFixture fixture)
{
    private static readonly Guid ContractDocumentTypeId = Guid.Parse("33333333-3333-3333-3333-333333333301");
    private static readonly Guid DefaultContractWorkflowId = Guid.Parse("44444444-4444-4444-4444-444444444401");
    private static readonly Guid SalesUserId = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid LegalUserId = Guid.Parse("22222222-2222-2222-2222-222222222205");
    private static readonly Guid ManagementUserId = Guid.Parse("22222222-2222-2222-2222-222222222206");

    private static async Task UploadSamplePdfAsync(
        HttpClient client,
        Guid contractId,
        string fileName = "ho-so-s04.pdf")
    {
        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\n%ABC Logistics Sprint 04 integration test\n%%EOF\n");
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(pdfBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(content, "files", fileName);

        var uploadResp = await client.PostAsync($"/api/contracts/{contractId}/attachments", form);
        Assert.Equal(HttpStatusCode.Created, uploadResp.StatusCode);
    }

    private static async Task<ContractDto> CreateSubmittableContractAsync(
        HttpClient salesClient,
        string name,
        string effectiveFrom = "2026-11-01",
        string effectiveTo = "2027-10-31")
    {
        var resp = await salesClient.PostAsJsonAsync("/api/contracts", new
        {
            contractName = name,
            customerId = TestData.ActiveCustomerId,
            effectiveFrom,
            effectiveTo,
            contractValue = 180_000_000m,
            currency = "VND",
            paymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày kể từ ngày xuất hóa đơn.",
            serviceTerms = "Dịch vụ vận chuyển container và khai báo hải quan trọn gói."
        });
        resp.EnsureSuccessStatusCode();
        var created = (await resp.Content.ReadFromJsonAsync<ContractDto>(TestData.Json))!;
        await UploadSamplePdfAsync(salesClient, created.Id);
        return created;
    }

    private static async Task<HttpResponseMessage> SubmitContractAsync(
        HttpClient client,
        Guid contractId,
        string? key = null,
        SubmitContractRequest? body = null)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"/api/contracts/{contractId}/submit");
        req.Headers.Add("Idempotency-Key", key ?? $"s04-sub-{Guid.NewGuid():N}");
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }
        return await client.SendAsync(req);
    }

    [Fact]
    public async Task Pb11_ApprovalProgressAndContractHolderEnrichment_WorkAcrossSingleAndMultiRounds()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");
        using var managerClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");

        // 1. Draft chưa gửi duyệt -> hasWorkflow = false, holder fields = null trên /api/contracts
        var contract = await CreateSubmittableContractAsync(salesClient, "Hợp đồng kiểm thử PB-11 tiến độ dùng chung");

        var draftProgress = await salesClient.GetFromJsonAsync<DocumentApprovalProgressResponse>(
            $"/api/approvals/progress?documentTypeCode=CONTRACT&documentId={contract.Id}",
            TestData.Json);
        Assert.NotNull(draftProgress);
        Assert.False(draftProgress.HasWorkflow);
        Assert.Equal(0, draftProgress.TotalRounds);
        Assert.Null(draftProgress.ActiveRound);
        Assert.Empty(draftProgress.CompletedSteps);
        Assert.Null(draftProgress.CurrentStep);
        Assert.Empty(draftProgress.RemainingSteps);

        var draftList = await salesClient.GetFromJsonAsync<PagedResult<ContractSummaryResponse>>(
            $"/api/contracts?search={Uri.EscapeDataString(contract.ContractCode)}",
            TestData.Json);
        var draftRow = Assert.Single(draftList!.Items, x => x.Id == contract.Id);
        Assert.Null(draftRow.CurrentStepOrder);
        Assert.Null(draftRow.CurrentAssigneeName);

        // 2. Document không tồn tại -> 404 CONTRACT_NOT_FOUND; loại hồ sơ không tồn tại -> 404 DOCUMENT_TYPE_NOT_FOUND
        var missingProgressResp = await salesClient.GetAsync(
            $"/api/approvals/progress?documentTypeCode=CONTRACT&documentId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingProgressResp.StatusCode);
        Assert.Equal("CONTRACT_NOT_FOUND", (await missingProgressResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        var missingTypeResp = await salesClient.GetAsync(
            $"/api/approvals/progress?documentTypeCode=UNKNOWN_DOC&documentId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingTypeResp.StatusCode);
        Assert.Equal("DOCUMENT_TYPE_NOT_FOUND", (await missingTypeResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // 3. Vòng 1 gửi duyệt -> Bước 1 giao Pháp chế (dung.pham)
        var r1Resp = await SubmitContractAsync(salesClient, contract.Id);
        Assert.Equal(HttpStatusCode.Created, r1Resp.StatusCode);
        var r1 = (await r1Resp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;

        var submittedList = await salesClient.GetFromJsonAsync<PagedResult<ContractSummaryResponse>>(
            $"/api/contracts?search={Uri.EscapeDataString(contract.ContractCode)}",
            TestData.Json);
        var submittedRow = Assert.Single(submittedList!.Items, x => x.Id == contract.Id);
        Assert.Equal(1, submittedRow.CurrentStepOrder);
        Assert.Equal(2, submittedRow.TotalSteps);
        Assert.Contains("Phạm Minh Dũng", submittedRow.CurrentAssigneeName);

        // Pháp chế yêu cầu chỉnh sửa ở Vòng 1 -> Sales gửi lại Vòng 2
        var revResp = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r1.WorkflowInstance.Id}/steps/{r1.WorkflowInstance.Steps[0].Id}/request-revision",
            new ApprovalDecisionRequest { Comment = "Đề nghị bổ sung điều khoản bảo hiểm hàng hóa." });
        Assert.Equal(HttpStatusCode.OK, revResp.StatusCode);

        var r2Resp = await SubmitContractAsync(salesClient, contract.Id);
        Assert.Equal(HttpStatusCode.Created, r2Resp.StatusCode);
        var r2 = (await r2Resp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;

        // Pháp chế duyệt Bước 1 ở Vòng 2 -> chuyển sang Bước 2 (Võ Hoàng Huy)
        var step1Approve = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{r2.WorkflowInstance.Id}/steps/{r2.WorkflowInstance.Steps[0].Id}/approve",
            new ApprovalDecisionRequest { Comment = "Đã bổ sung đầy đủ điều khoản pháp lý." });
        Assert.Equal(HttpStatusCode.OK, step1Approve.StatusCode);

        // Kiểm tra /api/contracts phản ánh đúng người giữ Bước 2
        var step2List = await salesClient.GetFromJsonAsync<PagedResult<ContractSummaryResponse>>(
            $"/api/contracts?search={Uri.EscapeDataString(contract.ContractCode)}",
            TestData.Json);
        var step2Row = Assert.Single(step2List!.Items, x => x.Id == contract.Id);
        Assert.Equal(2, step2Row.CurrentStepOrder);
        Assert.Equal(2, step2Row.TotalSteps);
        Assert.Contains("Võ Hoàng Huy", step2Row.CurrentAssigneeName);

        // Kiểm tra /api/approvals/progress tách 3 nhóm bước + lưu 2 vòng + instanceVersion + canCurrentUserAct chuẩn
        var progressAsManager = await managerClient.GetFromJsonAsync<DocumentApprovalProgressResponse>(
            $"/api/approvals/progress?documentTypeCode=CONTRACT&documentId={contract.Id}",
            TestData.Json);
        Assert.NotNull(progressAsManager);
        Assert.True(progressAsManager.HasWorkflow);
        Assert.Equal(2, progressAsManager.TotalRounds);
        Assert.NotNull(progressAsManager.ActiveRound);
        Assert.Equal(2, progressAsManager.ActiveRound!.RoundNumber);
        Assert.True(progressAsManager.ActiveRound.InstanceVersion >= 2);
        Assert.Single(progressAsManager.CompletedSteps);
        Assert.NotNull(progressAsManager.CurrentStep);
        Assert.Equal(2, progressAsManager.CurrentStep!.StepOrder);
        Assert.True(progressAsManager.CurrentStep.CanCurrentUserAct);
        Assert.Empty(progressAsManager.RemainingSteps);
        Assert.Equal(2, progressAsManager.Rounds.Count);

        var progressAsSales = await salesClient.GetFromJsonAsync<DocumentApprovalProgressResponse>(
            $"/api/approvals/progress?documentTypeCode=CONTRACT&documentId={contract.Id}",
            TestData.Json);
        Assert.False(progressAsSales!.CurrentStep!.CanCurrentUserAct);
    }

    [Fact]
    public async Task Pb12_ContractLifecycleBranchesTimezoneIdempotencyAuditActorAndAdminTrigger_WorkCorrectly()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");

        // RBAC: Non-Admin không được gọi POST /api/admin/jobs/contract-lifecycle/run
        var forbiddenJob = await salesClient.PostAsync("/api/admin/jobs/contract-lifecycle/run", null);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenJob.StatusCode);

        // Tạo 5 hợp đồng thử nghiệm với các mốc ngày xung quanh ngày đánh giá 2026-12-17 (UTC+7)
        var evalDate = new DateOnly(2026, 12, 17);
        var cApprovedToActive = await TestData.CreateContractAsync(salesClient, "HĐ Approved đến hạn kích hoạt");
        var cApprovedFuture = await TestData.CreateContractAsync(salesClient, "HĐ Approved tương lai chưa kích hoạt");
        var cApprovedToExpired = await TestData.CreateContractAsync(salesClient, "HĐ Approved duyệt muộn đã quá hạn");
        var cActiveToExpired = await TestData.CreateContractAsync(salesClient, "HĐ Active đã quá hạn");
        var cActiveLastDay = await TestData.CreateContractAsync(salesClient, "HĐ Active đúng ngày cuối hiệu lực");

        await using (var db = fixture.CreateDbContext())
        {
            await SetContractLifecycleStateAsync(db, cApprovedToActive.Id, ContractStatusConstants.Approved, new DateOnly(2026, 12, 17), new DateOnly(2027, 12, 16));
            await SetContractLifecycleStateAsync(db, cApprovedFuture.Id, ContractStatusConstants.Approved, new DateOnly(2026, 12, 18), new DateOnly(2027, 12, 17));
            await SetContractLifecycleStateAsync(db, cApprovedToExpired.Id, ContractStatusConstants.Approved, new DateOnly(2026, 11, 1), new DateOnly(2026, 12, 10));
            await SetContractLifecycleStateAsync(db, cActiveToExpired.Id, ContractStatusConstants.Active, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 16));
            await SetContractLifecycleStateAsync(db, cActiveLastDay.Id, ContractStatusConstants.Active, new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 17));
        }

        // Chạy tác vụ nền với FakeDateTimeProvider ở 2026-12-16 17:30Z (= 2026-12-17 00:30 VN)
        var fakeClock = new FixedDateTimeProvider(new DateTime(2026, 12, 16, 17, 30, 0, DateTimeKind.Utc));
        ContractLifecycleRunResult firstRun;
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var anonUser = new AnonymousCurrentUserService();
            var audit = new AuditLogService(db, anonUser, fakeClock);
            var outbox = new OutboxService(db, fakeClock, Options.Create(new BackgroundWorkersOptions()));
            var svc = new ContractLifecycleService(
                db, fakeClock, anonUser, audit, outbox, NullLogger<ContractLifecycleService>.Instance);

            firstRun = await svc.RunAsync(asOfDate: null, isManualTrigger: false);
            Assert.True(firstRun.LockAcquired);
            Assert.Equal(evalDate, firstRun.EvaluatedDate);
            Assert.Contains(cApprovedToActive.ContractCode, firstRun.ActivatedContractCodes);
            Assert.Contains(cApprovedToExpired.ContractCode, firstRun.ExpiredContractCodes);
            Assert.Contains(cActiveToExpired.ContractCode, firstRun.ExpiredContractCodes);
            Assert.DoesNotContain(cApprovedFuture.ContractCode, firstRun.ActivatedContractCodes);
            Assert.DoesNotContain(cActiveLastDay.ContractCode, firstRun.ExpiredContractCodes);

            // Chạy lần 2 cùng ngày -> idempotent hoàn toàn (0 kích hoạt, 0 hết hạn)
            var secondRun = await svc.RunAsync(asOfDate: null, isManualTrigger: false);
            Assert.True(secondRun.LockAcquired);
            Assert.Equal(0, secondRun.ActivatedCount);
            Assert.Equal(0, secondRun.ExpiredCount);
        }

        // Kiểm chứng trạng thái DB, AuditLog SYSTEM (actorId == null, actorRole == System) & OutboxEvent
        await using (var verifyDb = fixture.CreateDbContext())
        {
            Assert.Equal(ContractStatusConstants.Active, (await verifyDb.Contracts.FindAsync(cApprovedToActive.Id))!.Status);
            Assert.Equal(ContractStatusConstants.Approved, (await verifyDb.Contracts.FindAsync(cApprovedFuture.Id))!.Status);
            Assert.Equal(ContractStatusConstants.Expired, (await verifyDb.Contracts.FindAsync(cApprovedToExpired.Id))!.Status);
            Assert.Equal(ContractStatusConstants.Expired, (await verifyDb.Contracts.FindAsync(cActiveToExpired.Id))!.Status);
            Assert.Equal(ContractStatusConstants.Active, (await verifyDb.Contracts.FindAsync(cActiveLastDay.Id))!.Status);

            var sysAudit = await verifyDb.AuditLogs
                .AsNoTracking()
                .SingleAsync(a => a.EntityId == cApprovedToActive.Id && a.Action == AuditActionConstants.Actions.AutoActivate);
            Assert.Null(sysAudit.ActorId);
            Assert.Equal(AuditActionConstants.SystemActors.BackgroundJobName, sysAudit.ActorName);
            Assert.Equal(AuditActionConstants.SystemActors.BackgroundJobRole, sysAudit.ActorRole);

            var outboxActivated = await verifyDb.OutboxEvents
                .AsNoTracking()
                .SingleAsync(o => o.AggregateId == cApprovedToActive.Id && o.EventType == OutboxEventTypes.ContractActivated);
            Assert.Equal(OutboxEventStatuses.Pending, outboxActivated.Status);

            var outboxExpired = await verifyDb.OutboxEvents
                .AsNoTracking()
                .SingleAsync(o => o.AggregateId == cActiveToExpired.Id && o.EventType == OutboxEventTypes.ContractExpired);
            Assert.Equal(OutboxEventStatuses.Pending, outboxExpired.Status);
        }

        // Xử lý Outbox để kiểm chứng TC-PB13-07 (fallback CreatedBy -> SalesUserId nhận thông báo contract.expired)
        var processResp = await adminClient.PostAsync("/api/admin/outbox-events/process-now", null);
        Assert.Equal(HttpStatusCode.OK, processResp.StatusCode);

        var salesNotifs = await salesClient.GetFromJsonAsync<NotificationPagedResponse>(
            "/api/notifications?page=1&pageSize=50",
            TestData.Json);
        Assert.Contains(salesNotifs!.Items, n =>
            n.EntityId == cActiveToExpired.Id &&
            n.EventType == OutboxEventTypes.ContractExpired &&
            n.Severity == NotificationSeverities.Warning);

        // Kiểm chứng Admin kích hoạt thủ công qua API /api/admin/jobs/contract-lifecycle/run
        var manualJobResp = await adminClient.PostAsync("/api/admin/jobs/contract-lifecycle/run", null);
        Assert.Equal(HttpStatusCode.OK, manualJobResp.StatusCode);
        var manualResult = await manualJobResp.Content.ReadFromJsonAsync<ContractLifecycleRunResult>(TestData.Json);
        Assert.NotNull(manualResult);
        Assert.True(manualResult.LockAcquired);
    }

    [Fact]
    public async Task Pb12_Ctr06_DeleteContractDraftVsProtectedStatesAndCodeSequenceNonReuse()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");

        // 1. Tạo Draft có tệp đính kèm, kiểm tra non-Sales/Admin (Legal) bị 403
        var draftToDelete = await CreateSubmittableContractAsync(salesClient, "Hợp đồng bản nháp sẽ xóa CTR-06");
        var legalDeleteResp = await legalClient.DeleteAsync($"/api/contracts/{draftToDelete.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, legalDeleteResp.StatusCode);

        // 2. Sales xóa thành công bản nháp -> 204 No Content + AuditLog DELETE
        var deleteResp = await salesClient.DeleteAsync($"/api/contracts/{draftToDelete.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        var getDeleted = await salesClient.GetAsync($"/api/contracts/{draftToDelete.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeleted.StatusCode);

        var deleteLogs = await adminClient.GetFromJsonAsync<PagedResult<AuditLogResponse>>(
            $"/api/audit-logs?entityType=Contract&entityId={draftToDelete.Id}&action=DELETE",
            TestData.Json);
        Assert.Single(deleteLogs!.Items);

        // 3. TC-PB12-13: Chống tái sử dụng mã hợp đồng sau khi xóa (document_code_sequences)
        var nextContract = await TestData.CreateContractAsync(salesClient, "Hợp đồng sau khi xóa bản nháp");
        Assert.NotEqual(draftToDelete.ContractCode, nextContract.ContractCode);
        var deletedSeq = int.Parse(draftToDelete.ContractCode.Split('-').Last());
        var nextSeq = int.Parse(nextContract.ContractCode.Split('-').Last());
        Assert.True(nextSeq > deletedSeq, $"Expected {nextContract.ContractCode} > {draftToDelete.ContractCode}");

        // 4. CTR-06: Chặn xóa hợp đồng Submitted, Active, và Draft/RevisionRequested đã có WorkflowInstance
        var submittedContract = await CreateSubmittableContractAsync(salesClient, "Hợp đồng đang gửi duyệt không được xóa");
        var subResp = await SubmitContractAsync(salesClient, submittedContract.Id);
        Assert.Equal(HttpStatusCode.Created, subResp.StatusCode);
        var sub = (await subResp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;

        var delSubmitted = await salesClient.DeleteAsync($"/api/contracts/{submittedContract.Id}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, delSubmitted.StatusCode);
        Assert.Equal("CONTRACT_DELETE_FORBIDDEN", (await delSubmitted.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // Yêu cầu chỉnh sửa để HĐ có lịch sử WorkflowInstance rồi ép status Draft -> vẫn bị chặn xóa 422!
        var reqRev = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{sub.WorkflowInstance.Id}/steps/{sub.WorkflowInstance.Steps[0].Id}/request-revision",
            new ApprovalDecisionRequest { Comment = "Yêu cầu sửa để kiểm tra khóa xóa lịch sử." });
        Assert.Equal(HttpStatusCode.OK, reqRev.StatusCode);

        var delRevision = await salesClient.DeleteAsync($"/api/contracts/{submittedContract.Id}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, delRevision.StatusCode);
        Assert.Equal("CONTRACT_DELETE_FORBIDDEN", (await delRevision.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        await using (var db = fixture.CreateDbContext())
        {
            await SetContractLifecycleStateAsync(db, nextContract.Id, ContractStatusConstants.Active, new DateOnly(2026, 1, 1), new DateOnly(2027, 12, 31));
        }
        var delActive = await adminClient.DeleteAsync($"/api/contracts/{nextContract.Id}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, delActive.StatusCode);
        Assert.Equal("CONTRACT_DELETE_FORBIDDEN", (await delActive.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);
    }

    [Fact]
    public async Task Pb13AndPb14_FaultInjectionApr07_DeadLetterRetrySkipLockedAndDedup_WorkEndToEnd()
    {
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");
        using var managerClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");

        // RBAC: Non-Admin bị chặn 403 trên /api/admin/outbox-events/**
        Assert.Equal(HttpStatusCode.Forbidden, (await salesClient.GetAsync("/api/admin/outbox-events")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await legalClient.PostAsync("/api/admin/outbox-events/process-now", null)).StatusCode);

        // 1. Chạy toàn trình duyệt 2 bước để sinh sự kiện workflow.approved
        var contract = await CreateSubmittableContractAsync(salesClient, "Hợp đồng kiểm thử Fault-Injection APR-07");
        var submitResp = await SubmitContractAsync(salesClient, contract.Id);
        Assert.Equal(HttpStatusCode.Created, submitResp.StatusCode);
        var submitted = (await submitResp.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;

        var step1Resp = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{submitted.WorkflowInstance.Id}/steps/{submitted.WorkflowInstance.Steps[0].Id}/approve",
            new ApprovalDecisionRequest { Comment = "Pháp chế đồng ý." });
        Assert.Equal(HttpStatusCode.OK, step1Resp.StatusCode);

        var step2Resp = await managerClient.PostAsJsonAsync(
            $"/api/approvals/instances/{submitted.WorkflowInstance.Id}/steps/{submitted.WorkflowInstance.Steps[1].Id}/approve",
            new ApprovalDecisionRequest { Comment = "Ban Giám đốc phê duyệt hoàn tất." });
        Assert.Equal(HttpStatusCode.OK, step2Resp.StatusCode);

        // Tìm đúng sự kiện workflow.approved vừa enqueue nguyên tử cùng giao dịch phê duyệt
        Guid approvedEventId;
        await using (var db = fixture.CreateDbContext())
        {
            var contractEntity = await db.Contracts.AsNoTracking().SingleAsync(c => c.Id == contract.Id);
            Assert.Equal(ContractStatusConstants.Approved, contractEntity.Status);

            var approvedEvent = await db.OutboxEvents
                .SingleAsync(o => o.AggregateId == submitted.WorkflowInstance.Id && o.EventType == OutboxEventTypes.WorkflowApproved);
            approvedEventId = approvedEvent.Id;
            approvedEvent.MaxRetries = 2;
            await db.SaveChangesAsync();
        }

        // 2. FAULT-INJECTION APR-07: Kênh thông báo lỗi liên tục -> Contract Approved vẫn nguyên vẹn,
        //    Outbox tăng RetryCount + backoff rồi chuyển Failed khi chạm MaxRetries
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var clock = scope.ServiceProvider.GetRequiredService<IDateTimeProvider>();
            var failingHandler = new NotificationOutboxEventHandler(db, new FailingDeliveryChannel("Simulated notification channel outage"));
            var processor = new OutboxProcessor(
                db,
                [failingHandler],
                clock,
                Options.Create(new BackgroundWorkersOptions
                {
                    OutboxBatchSize = 50,
                    OutboxBaseRetryDelaySeconds = 5,
                    OutboxMaxRetryDelaySeconds = 300,
                    OutboxLeaseSeconds = 60
                }),
                NullLogger<OutboxProcessor>.Instance);

            // Lần 1 thất bại -> RetryCount = 1, Status = Pending, NextAttemptAt > Now
            var run1 = await processor.ProcessPendingBatchAsync();
            Assert.True(run1.RetriedCount >= 1);

            var afterFail1 = await db.OutboxEvents.AsNoTracking().SingleAsync(x => x.Id == approvedEventId);
            Assert.Equal(OutboxEventStatuses.Pending, afterFail1.Status);
            Assert.Equal(1, afterFail1.RetryCount);
            Assert.Contains("Simulated notification channel outage", afterFail1.LastError);
            Assert.True(afterFail1.NextAttemptAt > afterFail1.CreatedAt);

            // Đẩy NextAttemptAt về quá khứ để chạy lần 2 chạm MaxRetries (2) -> Failed
            await db.OutboxEvents
                .Where(x => x.Id == approvedEventId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.NextAttemptAt, DateTime.UtcNow.AddSeconds(-10)));

            var run2 = await processor.ProcessPendingBatchAsync();
            Assert.True(run2.FailedCount >= 1);

            var afterFail2 = await db.OutboxEvents.AsNoTracking().SingleAsync(x => x.Id == approvedEventId);
            Assert.Equal(OutboxEventStatuses.Failed, afterFail2.Status);
            Assert.Equal(2, afterFail2.RetryCount);

            // Xác nhận Hợp đồng vẫn Approved 100% không bị rollback dù thông báo lỗi
            var contractStillApproved = await db.Contracts.AsNoTracking().SingleAsync(c => c.Id == contract.Id);
            Assert.Equal(ContractStatusConstants.Approved, contractStillApproved.Status);
        }

        // 3. Admin xem GET /api/admin/outbox-events?status=Failed -> thấy sự kiện + bấm Retry -> Process-Now -> Processed
        var failedList = await adminClient.GetFromJsonAsync<OutboxEventPagedResponse>(
            "/api/admin/outbox-events?status=Failed&page=1&pageSize=20",
            TestData.Json);
        Assert.Contains(failedList!.Items, x => x.Id == approvedEventId);
        Assert.True(failedList.Summary.FailedCount >= 1);

        var retryResp = await adminClient.PostAsync($"/api/admin/outbox-events/{approvedEventId}/retry", null);
        Assert.Equal(HttpStatusCode.OK, retryResp.StatusCode);
        var retried = await retryResp.Content.ReadFromJsonAsync<OutboxEventResponse>(TestData.Json);
        Assert.Equal(OutboxEventStatuses.Pending, retried!.Status);
        Assert.Equal(0, retried.RetryCount);

        // Ghi AuditLog RETRY_OUTBOX
        var retryAudit = await adminClient.GetFromJsonAsync<PagedResult<AuditLogResponse>>(
            $"/api/audit-logs?entityType=OutboxEvent&entityId={approvedEventId}&action=RETRY_OUTBOX",
            TestData.Json);
        Assert.Single(retryAudit!.Items);

        // Chạy process-now với kênh thật -> Processed và sinh đúng 1 thông báo Success cho Sales
        var processNowResp = await adminClient.PostAsync("/api/admin/outbox-events/process-now", null);
        Assert.Equal(HttpStatusCode.OK, processNowResp.StatusCode);

        await using (var verifyDb = fixture.CreateDbContext())
        {
            var processedEv = await verifyDb.OutboxEvents.AsNoTracking().SingleAsync(x => x.Id == approvedEventId);
            Assert.Equal(OutboxEventStatuses.Processed, processedEv.Status);
            Assert.NotNull(processedEv.ProcessedAt);
            Assert.Null(processedEv.LastError);

            var deliveredNotifs = await verifyDb.Notifications
                .AsNoTracking()
                .Where(n => n.OutboxEventId == approvedEventId && n.RecipientUserId == SalesUserId)
                .ToListAsync();
            var singleNotif = Assert.Single(deliveredNotifs);
            Assert.Equal(NotificationSeverities.Success, singleNotif.Severity);
            Assert.Equal($"/contracts/{contract.Id}", singleNotif.ActionUrl);

            // TC-PB13-08: Gọi lại handler trên cùng OutboxEvent -> dedup_key chống tạo trùng & không crash
            await using var dedupScope = fixture.Services.CreateAsyncScope();
            var dedupHandler = dedupScope.ServiceProvider.GetServices<IOutboxEventHandler>()
                .OfType<NotificationOutboxEventHandler>()
                .Single();
            await dedupHandler.HandleAsync(processedEv);

            var countAfterRedelivery = await verifyDb.Notifications
                .CountAsync(n => n.OutboxEventId == approvedEventId && n.RecipientUserId == SalesUserId);
            Assert.Equal(1, countAfterRedelivery);
        }

        // 4. Retry sự kiện đã Processed -> 422 OUTBOX_EVENT_RETRY_FORBIDDEN; ID không tồn tại -> 404
        var retryProcessedResp = await adminClient.PostAsync($"/api/admin/outbox-events/{approvedEventId}/retry", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, retryProcessedResp.StatusCode);
        Assert.Equal("OUTBOX_EVENT_RETRY_FORBIDDEN", (await retryProcessedResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        var retryMissingResp = await adminClient.PostAsync($"/api/admin/outbox-events/{Guid.NewGuid()}/retry", null);
        Assert.Equal(HttpStatusCode.NotFound, retryMissingResp.StatusCode);
        Assert.Equal("OUTBOX_EVENT_NOT_FOUND", (await retryMissingResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // 5. TC-PB14-07 & TC-PB14-08 & 0-handler guard:
        //    SKIP LOCKED song song + thu hồi lease quá hạn + chặn âm thầm Processed khi thiếu handler
        var concurrentEventId = Guid.NewGuid();
        var staleEventId = Guid.NewGuid();
        var unknownEventId = Guid.NewGuid();
        var sampleContractId = contract.Id;
        var samplePayload = System.Text.Json.JsonSerializer.Serialize(new WorkflowOutboxPayload
        {
            WorkflowInstanceId = Guid.NewGuid(),
            DocumentTypeCode = DocumentTypeCodes.Contract,
            DocumentId = sampleContractId,
            DocumentCode = contract.ContractCode,
            DocumentTitle = contract.ContractName,
            StepOrder = 1,
            TotalSteps = 1,
            StepName = "Kiểm thử đồng thời",
            SubmittedByUserId = SalesUserId,
            ActedByName = "BGD-001 | Võ Hoàng Huy"
        });

        await using (var seedDb = fixture.CreateDbContext())
        {
            seedDb.OutboxEvents.AddRange(
                new OutboxEvent
                {
                    Id = concurrentEventId,
                    EventType = OutboxEventTypes.WorkflowApproved,
                    AggregateType = OutboxAggregateTypes.WorkflowInstance,
                    AggregateId = Guid.NewGuid(),
                    PayloadJson = samplePayload,
                    IdempotencyKey = $"skip-locked-{Guid.NewGuid():N}",
                    Status = OutboxEventStatuses.Pending,
                    NextAttemptAt = DateTime.UtcNow.AddSeconds(-5),
                    CreatedAt = DateTime.UtcNow
                },
                new OutboxEvent
                {
                    Id = staleEventId,
                    EventType = OutboxEventTypes.WorkflowApproved,
                    AggregateType = OutboxAggregateTypes.WorkflowInstance,
                    AggregateId = Guid.NewGuid(),
                    PayloadJson = samplePayload,
                    IdempotencyKey = $"stale-lease-{Guid.NewGuid():N}",
                    Status = OutboxEventStatuses.Processing,
                    LockedUntil = DateTime.UtcNow.AddMinutes(-2),
                    NextAttemptAt = DateTime.UtcNow.AddMinutes(-3),
                    CreatedAt = DateTime.UtcNow.AddMinutes(-3)
                },
                new OutboxEvent
                {
                    Id = unknownEventId,
                    EventType = "unknown.unhandled_event",
                    AggregateType = OutboxAggregateTypes.Contract,
                    AggregateId = sampleContractId,
                    PayloadJson = "{}",
                    IdempotencyKey = $"unknown-evt-{Guid.NewGuid():N}",
                    Status = OutboxEventStatuses.Pending,
                    MaxRetries = 1,
                    NextAttemptAt = DateTime.UtcNow.AddSeconds(-5),
                    CreatedAt = DateTime.UtcNow
                });
            await seedDb.SaveChangesAsync();
        }

        // Chạy 2 worker song song bằng 2 scope độc lập
        var t1 = Task.Run(async () =>
        {
            await using var s = fixture.Services.CreateAsyncScope();
            return await s.ServiceProvider.GetRequiredService<IOutboxProcessor>().ProcessPendingBatchAsync();
        });
        var t2 = Task.Run(async () =>
        {
            await using var s = fixture.Services.CreateAsyncScope();
            return await s.ServiceProvider.GetRequiredService<IOutboxProcessor>().ProcessPendingBatchAsync();
        });
        await Task.WhenAll(t1, t2);

        await using (var checkDb = fixture.CreateDbContext())
        {
            var evConcurrent = await checkDb.OutboxEvents.AsNoTracking().SingleAsync(x => x.Id == concurrentEventId);
            var evStale = await checkDb.OutboxEvents.AsNoTracking().SingleAsync(x => x.Id == staleEventId);
            var evUnknown = await checkDb.OutboxEvents.AsNoTracking().SingleAsync(x => x.Id == unknownEventId);

            Assert.Equal(OutboxEventStatuses.Processed, evConcurrent.Status);
            Assert.Equal(OutboxEventStatuses.Processed, evStale.Status);
            Assert.Equal(OutboxEventStatuses.Failed, evUnknown.Status);
            Assert.Contains("IOutboxEventHandler", evUnknown.LastError);

            Assert.Equal(1, await checkDb.Notifications.CountAsync(n => n.OutboxEventId == concurrentEventId));
            Assert.Equal(1, await checkDb.Notifications.CountAsync(n => n.OutboxEventId == staleEventId));
        }
    }

    [Fact]
    public async Task Pb27_PersonalNotificationsApi_EnforcesStrictAntiIdorAndReadAllIsolation()
    {
        using var anonClient = fixture.CreateClient();
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");

        // 1. Ẩn danh bị chặn 401 trên tất cả endpoint /api/notifications/**
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.GetAsync("/api/notifications")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.GetAsync("/api/notifications/unread-count")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.PatchAsync($"/api/notifications/{Guid.NewGuid()}/read", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.PatchAsync("/api/notifications/read-all", null)).StatusCode);

        // 2. Tạo thông báo riêng cho Sales và riêng cho Legal để kiểm chứng cô lập tuyệt đối
        var salesNotif1 = Guid.NewGuid();
        var salesNotif2 = Guid.NewGuid();
        var legalNotif = Guid.NewGuid();

        await using (var db = fixture.CreateDbContext())
        {
            db.Notifications.AddRange(
                new Notification
                {
                    Id = salesNotif1,
                    RecipientUserId = SalesUserId,
                    EventType = OutboxEventTypes.WorkflowApproved,
                    Title = "Thông báo Sales 1",
                    Message = "Nội dung 1",
                    Severity = NotificationSeverities.Success,
                    DedupKey = $"pb27-s1-{Guid.NewGuid():N}",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow.AddSeconds(-2)
                },
                new Notification
                {
                    Id = salesNotif2,
                    RecipientUserId = SalesUserId,
                    EventType = OutboxEventTypes.WorkflowRevisionRequested,
                    Title = "Thông báo Sales 2",
                    Message = "Nội dung 2",
                    Severity = NotificationSeverities.Warning,
                    DedupKey = $"pb27-s2-{Guid.NewGuid():N}",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow.AddSeconds(-1)
                },
                new Notification
                {
                    Id = legalNotif,
                    RecipientUserId = LegalUserId,
                    EventType = OutboxEventTypes.WorkflowSubmitted,
                    Title = "Thông báo Pháp chế bí mật",
                    Message = "Nội dung riêng tư của Pháp chế",
                    Severity = NotificationSeverities.Warning,
                    DedupKey = $"pb27-l1-{Guid.NewGuid():N}",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                });
            await db.SaveChangesAsync();
        }

        // 3. Anti-IDOR (TC-PB27-05): Sales không thể đọc/đánh dấu thông báo của Legal -> 404 NOTIFICATION_NOT_FOUND
        var idorResp = await salesClient.PatchAsync($"/api/notifications/{legalNotif}/read", null);
        Assert.Equal(HttpStatusCode.NotFound, idorResp.StatusCode);
        Assert.Equal("NOTIFICATION_NOT_FOUND", (await idorResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // 4. Đánh dấu đã đọc 1 thông báo của chính mình & kiểm chứng idempotent (ReadAt không đổi)
        var read1 = await salesClient.PatchAsync($"/api/notifications/{salesNotif1}/read", null);
        Assert.Equal(HttpStatusCode.OK, read1.StatusCode);
        var read1Dto = (await read1.Content.ReadFromJsonAsync<NotificationResponse>(TestData.Json))!;
        Assert.True(read1Dto.IsRead);
        Assert.NotNull(read1Dto.ReadAt);

        var read1Again = await salesClient.PatchAsync($"/api/notifications/{salesNotif1}/read", null);
        Assert.Equal(HttpStatusCode.OK, read1Again.StatusCode);
        var read1AgainDto = (await read1Again.Content.ReadFromJsonAsync<NotificationResponse>(TestData.Json))!;
        Assert.NotNull(read1AgainDto.ReadAt);
        Assert.True(
            Math.Abs((read1Dto.ReadAt!.Value - read1AgainDto.ReadAt!.Value).TotalMilliseconds) < 1,
            $"Expected idempotent ReadAt (within PostgreSQL microsecond precision), got {read1Dto.ReadAt:O} vs {read1AgainDto.ReadAt:O}.");

        // 5. Lọc unreadOnly=true chỉ trả mục chưa đọc của Sales (không chứa legalNotif và salesNotif1)
        var salesUnread = await salesClient.GetFromJsonAsync<NotificationPagedResponse>(
            "/api/notifications?unreadOnly=true&page=1&pageSize=50",
            TestData.Json);
        Assert.Contains(salesUnread!.Items, x => x.Id == salesNotif2);
        Assert.DoesNotContain(salesUnread.Items, x => x.Id == salesNotif1);
        Assert.DoesNotContain(salesUnread.Items, x => x.Id == legalNotif);

        // 6. PATCH /read-all của Sales chỉ tác động lên Sales, không đụng tới thông báo của Legal
        var legalUnreadBefore = (await legalClient.GetFromJsonAsync<UnreadCountResponse>("/api/notifications/unread-count", TestData.Json))!.UnreadCount;
        Assert.True(legalUnreadBefore >= 1);

        var markAllResp = await salesClient.PatchAsync("/api/notifications/read-all", null);
        Assert.Equal(HttpStatusCode.OK, markAllResp.StatusCode);
        var markAllDto = (await markAllResp.Content.ReadFromJsonAsync<MarkAllReadResponse>(TestData.Json))!;
        Assert.Equal(0, markAllDto.UnreadCount);
        Assert.True(markAllDto.MarkedCount >= 1);

        var legalUnreadAfter = (await legalClient.GetFromJsonAsync<UnreadCountResponse>("/api/notifications/unread-count", TestData.Json))!.UnreadCount;
        Assert.Equal(legalUnreadBefore, legalUnreadAfter);
    }

    [Fact]
    public async Task SecurityHardening_JwtRevocationAdminGuardsAttachmentSecurityAndAuditFilters_WorkEndToEnd()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");

        // TC-SEC-01: Thu hồi JWT tức thì khi Admin đổi Role hoặc đặt lại mật khẩu
        var tempUsername = $"secuser_{Guid.NewGuid().ToString("N")[..8]}";
        var createUserResp = await adminClient.PostAsJsonAsync("/api/users", new CreateUserRequest
        {
            EmployeeCode = $"NV-SEC-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
            Username = tempUsername,
            FullName = "Nhân sự kiểm thử bảo mật",
            Email = $"{tempUsername}@abclogistics.vn",
            Role = RoleConstants.Sales,
            Department = "Phòng Kinh doanh",
            Password = "SecUser@123"
        });
        Assert.Equal(HttpStatusCode.Created, createUserResp.StatusCode);
        var tempUser = (await createUserResp.Content.ReadFromJsonAsync<UserResponse>(TestData.Json))!;

        try
        {
            using var tempClientBeforeRoleChange = await fixture.CreateAuthenticatedClientAsync(tempUsername, "SecUser@123");
            Assert.Equal(HttpStatusCode.OK, (await tempClientBeforeRoleChange.GetAsync("/api/auth/me")).StatusCode);

            // Admin đổi Role -> JWT cũ lập tức bị thu hồi 401
            var roleUpdateResp = await adminClient.PutAsJsonAsync($"/api/users/{tempUser.Id}", new UpdateUserRequest
            {
                FullName = tempUser.FullName,
                Email = tempUser.Email,
                Role = RoleConstants.Operations,
                Department = "Phòng Khai thác"
            });
            Assert.Equal(HttpStatusCode.OK, roleUpdateResp.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await tempClientBeforeRoleChange.GetAsync("/api/auth/me")).StatusCode);

            // Đăng nhập lại rồi Admin đổi mật khẩu -> JWT mới lại lập tức bị thu hồi 401
            using var tempClientBeforePwdReset = await fixture.CreateAuthenticatedClientAsync(tempUsername, "SecUser@123");
            Assert.Equal(HttpStatusCode.OK, (await tempClientBeforePwdReset.GetAsync("/api/auth/me")).StatusCode);

            var pwdUpdateResp = await adminClient.PutAsJsonAsync($"/api/users/{tempUser.Id}", new UpdateUserRequest
            {
                FullName = tempUser.FullName,
                Email = tempUser.Email,
                Role = RoleConstants.Operations,
                Department = "Phòng Khai thác",
                NewPassword = "SecUser@456"
            });
            Assert.Equal(HttpStatusCode.OK, pwdUpdateResp.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await tempClientBeforePwdReset.GetAsync("/api/auth/me")).StatusCode);

            // TC-SEC-02: Chặn Admin tự hạ vai trò chính mình -> 422 ADMIN_ROLE_CHANGE_FORBIDDEN
            var adminMe = (await adminClient.GetFromJsonAsync<UserResponse>("/api/auth/me", TestData.Json))!;
            var selfDemoteResp = await adminClient.PutAsJsonAsync($"/api/users/{adminMe.Id}", new UpdateUserRequest
            {
                FullName = adminMe.FullName,
                Email = adminMe.Email,
                Role = RoleConstants.Sales,
                Department = "Phòng Kinh doanh"
            });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, selfDemoteResp.StatusCode);
            Assert.Equal("ADMIN_ROLE_CHANGE_FORBIDDEN", (await selfDemoteResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);
        }
        finally
        {
            await using var cleanupDb = fixture.CreateDbContext();
            await cleanupDb.Users.Where(u => u.Id == tempUser.Id).ExecuteDeleteAsync();
        }

        // TC-SEC-03 & TC-SEC-04: Magic bytes giả (400 INVALID_ATTACHMENT), tên tệp chứa \, khóa CTR-01 & IDOR chéo HĐ
        var contract1 = await TestData.CreateContractAsync(salesClient, "Hợp đồng H1 kiểm thử bảo mật tệp");
        var contract2 = await TestData.CreateContractAsync(salesClient, "Hợp đồng H2 kiểm thử IDOR tệp");

        // Tệp .pdf chứa HTML giả -> 400 INVALID_ATTACHMENT
        using (var fakeForm = new MultipartFormDataContent())
        {
            var fakePdf = new ByteArrayContent(Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>"));
            fakePdf.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            fakeForm.Add(fakePdf, "files", "gia-mao.pdf");

            var fakeUpload = await salesClient.PostAsync($"/api/contracts/{contract1.Id}/attachments", fakeForm);
            Assert.Equal(HttpStatusCode.BadRequest, fakeUpload.StatusCode);
            Assert.Equal("INVALID_ATTACHMENT", (await fakeUpload.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);
        }

        // Tên tệp chứa ký tự backslash Windows (..\..\hop-dong.pdf) được làm sạch an toàn
        Guid uploadedAttachmentId;
        using (var winSepForm = new MultipartFormDataContent())
        {
            var validPdf = new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4\n%Valid\n%%EOF\n"));
            validPdf.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            winSepForm.Add(validPdf, "files", @"..\..\secret\hop-dong-chuan.pdf");

            var okUpload = await salesClient.PostAsync($"/api/contracts/{contract1.Id}/attachments", winSepForm);
            Assert.Equal(HttpStatusCode.Created, okUpload.StatusCode);
            var uploadRes = (await okUpload.Content.ReadFromJsonAsync<UploadResultDto>(TestData.Json))!;
            var att = Assert.Single(uploadRes.Attachments);
            Assert.Equal("hop-dong-chuan.pdf", att.FileName);
            uploadedAttachmentId = att.Id;
        }

        // TC-SEC-04: Cross-contract IDOR GET /download và DELETE trên contract2 bằng attachmentId của contract1 -> 404
        Assert.Equal(HttpStatusCode.NotFound, (await salesClient.GetAsync($"/api/contracts/{contract2.Id}/attachments/{uploadedAttachmentId}/download")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await salesClient.DeleteAsync($"/api/contracts/{contract2.Id}/attachments/{uploadedAttachmentId}")).StatusCode);

        // Gửi duyệt contract1 -> khóa upload & delete tệp trên hợp đồng Submitted (422 CONTRACT_EDIT_FORBIDDEN)
        var submitC1 = await SubmitContractAsync(salesClient, contract1.Id);
        Assert.Equal(HttpStatusCode.Created, submitC1.StatusCode);
        var submittedC1 = (await submitC1.Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;

        using (var blockedForm = new MultipartFormDataContent())
        {
            var validPdf = new ByteArrayContent(Encoding.ASCII.GetBytes("%PDF-1.4\n%Blocked\n%%EOF\n"));
            validPdf.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            blockedForm.Add(validPdf, "files", "them-sau-submit.pdf");
            var uploadOnLocked = await salesClient.PostAsync($"/api/contracts/{contract1.Id}/attachments", blockedForm);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, uploadOnLocked.StatusCode);
            Assert.Equal("CONTRACT_EDIT_FORBIDDEN", (await uploadOnLocked.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);
        }

        var deleteOnLocked = await salesClient.DeleteAsync($"/api/contracts/{contract1.Id}/attachments/{uploadedAttachmentId}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, deleteOnLocked.StatusCode);
        Assert.Equal("CONTRACT_EDIT_FORBIDDEN", (await deleteOnLocked.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // TC-SEC-05: Từ chối contract1 -> PUT /api/contracts/{id} trả 422 CONTRACT_REJECTED_IMMUTABLE
        var rejectC1 = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{submittedC1.WorkflowInstance.Id}/steps/{submittedC1.WorkflowInstance.Steps[0].Id}/reject",
            new ApprovalDecisionRequest { Comment = "Từ chối để kiểm chứng TC-SEC-05 bất biến." });
        Assert.Equal(HttpStatusCode.OK, rejectC1.StatusCode);

        var putRejected = await salesClient.PutAsJsonAsync($"/api/contracts/{contract1.Id}", new UpdateContractRequest
        {
            ContractName = "Cố sửa hợp đồng đã từ chối",
            CustomerId = TestData.ActiveCustomerId,
            EffectiveFrom = new DateOnly(2026, 11, 1),
            EffectiveTo = new DateOnly(2027, 10, 31),
            ContractValue = 100_000_000m,
            Currency = "VND",
            PaymentTerms = "Thanh toán trong 30 ngày.",
            ServiceTerms = "Dịch vụ vận tải."
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, putRejected.StatusCode);
        Assert.Equal("CONTRACT_REJECTED_IMMUTABLE", (await putRejected.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // TC-SEC-06: PUT /api/workflow-definitions/{activeId} bị chặn 422 WORKFLOW_DEFINITION_IMMUTABLE
        var putActiveWf = await adminClient.PutAsJsonAsync($"/api/workflow-definitions/{DefaultContractWorkflowId}", new UpdateWorkflowDefinitionRequest
        {
            Name = "Cố ghi đè quy trình đang áp dụng",
            Steps =
            [
                new WorkflowStepDefinitionInput
                {
                    StepOrder = 1,
                    StepName = "Bước 1",
                    RequiredRole = RoleConstants.Legal,
                    DefaultAssigneeUserId = LegalUserId,
                    AllowReassign = true
                }
            ]
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, putActiveWf.StatusCode);
        Assert.Equal("WORKFLOW_DEFINITION_IMMUTABLE", (await putActiveWf.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // TC-SEC-07: Lọc GET /api/audit-logs theo ngày Việt Nam & exact-match action (không nhầm '_' là wildcard)
        var todayVnStr = new SystemDateTimeProvider().TodayVietnam.ToString("yyyy-MM-dd");
        var auditResp = await adminClient.GetFromJsonAsync<PagedResult<AuditLogResponse>>(
            $"/api/audit-logs?fromDate={todayVnStr}&toDate={todayVnStr}&action=UPLOAD_ATTACHMENT&entityType=Contract&pageSize=50",
            TestData.Json);
        Assert.NotNull(auditResp);
        Assert.NotEmpty(auditResp.Items);
        Assert.All(auditResp.Items, item =>
        {
            Assert.Equal("UPLOAD_ATTACHMENT", item.Action);
            Assert.Equal("Contract", item.EntityType);
        });
    }

    [Fact]
    public async Task Sprint03DeterministicEdgeCases_AllSixAud08Cases_PassDeterministically()
    {
        using var adminClient = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        using var salesClient = fixture.CreateSalesClient();
        using var legalClient = await fixture.CreateAuthenticatedClientAsync("dung.pham", "Legal@123");
        using var managerClient = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");

        // 1. TC-PB08-12: Tạo quy trình với defaultAssigneeUserId đang Locked -> 422 INVALID_STEP_ASSIGNEE
        var lockedUserName = $"locked_leg_{Guid.NewGuid().ToString("N")[..6]}";
        var createLocked = await adminClient.PostAsJsonAsync("/api/users", new CreateUserRequest
        {
            EmployeeCode = $"NV-LK-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
            Username = lockedUserName,
            FullName = "Pháp chế tạm khóa",
            Email = $"{lockedUserName}@abclogistics.vn",
            Role = RoleConstants.Legal,
            Department = "Phòng Pháp chế",
            Password = "Locked@123"
        });
        createLocked.EnsureSuccessStatusCode();
        var lockedUser = (await createLocked.Content.ReadFromJsonAsync<UserResponse>(TestData.Json))!;
        try
        {
            var lockResp = await adminClient.PatchAsJsonAsync($"/api/users/{lockedUser.Id}/status", new UpdateUserStatusRequest
            {
                Status = User.LockedStatus,
                Note = "Khóa để kiểm thử TC-PB08-12"
            });
            Assert.Equal(HttpStatusCode.OK, lockResp.StatusCode);

            var wfWithLocked = await adminClient.PostAsJsonAsync("/api/workflow-definitions", new CreateWorkflowDefinitionRequest
            {
                DocumentTypeId = ContractDocumentTypeId,
                Name = "Quy trình chứa người duyệt bị khóa",
                ActivateImmediately = false,
                Steps =
                [
                    new WorkflowStepDefinitionInput
                    {
                        StepOrder = 1,
                        StepName = "Rà soát pháp chế",
                        RequiredRole = RoleConstants.Legal,
                        DefaultAssigneeUserId = lockedUser.Id,
                        AllowReassign = true
                    }
                ]
            });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, wfWithLocked.StatusCode);
            Assert.Equal("INVALID_STEP_ASSIGNEE", (await wfWithLocked.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);
        }
        finally
        {
            await using var db = fixture.CreateDbContext();
            await db.Users.Where(u => u.Id == lockedUser.Id).ExecuteDeleteAsync();
        }

        // 2. TC-PB09-04: Submit hợp đồng có Khách hàng vừa chuyển Inactive -> 422 CUSTOMER_INACTIVE
        var tempCustCode = $"KH-INACT-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        var createCustResp = await salesClient.PostAsJsonAsync("/api/customers", new CreateCustomerRequest
        {
            CustomerCode = tempCustCode,
            CompanyName = "Công ty TNHH Kiểm thử Ngưng hợp tác",
            TaxCode = $"{Random.Shared.Next(100000000, 999999999)}0",
            LegalRepresentative = "Nguyễn Văn Đại Diện",
            ContactPerson = "Trần Thị Liên Hệ",
            Address = "Quận 1, TP.HCM",
            ContactEmail = $"{tempCustCode.ToLowerInvariant()}@example.vn",
            ContactPhone = "0909123456"
        });
        createCustResp.EnsureSuccessStatusCode();
        var tempCust = (await createCustResp.Content.ReadFromJsonAsync<CustomerResponse>(TestData.Json))!;

        Guid? custContractId = null;
        try
        {
            var custContractResp = await salesClient.PostAsJsonAsync("/api/contracts", new
            {
                contractName = "Hợp đồng kiểm thử khách hàng ngưng hợp tác",
                customerId = tempCust.Id,
                effectiveFrom = "2026-11-01",
                effectiveTo = "2027-10-31",
                contractValue = 50_000_000m,
                currency = "VND",
                paymentTerms = "Thanh toán trong 30 ngày.",
                serviceTerms = "Dịch vụ vận chuyển."
            });
            custContractResp.EnsureSuccessStatusCode();
            var custContract = (await custContractResp.Content.ReadFromJsonAsync<ContractDto>(TestData.Json))!;
            custContractId = custContract.Id;
            await UploadSamplePdfAsync(salesClient, custContract.Id);

            var deactivateCust = await adminClient.PatchAsJsonAsync($"/api/customers/{tempCust.Id}/status", new UpdateCustomerStatusRequest
            {
                Status = "Inactive",
                Note = "Tạm ngưng khách hàng để kiểm thử TC-PB09-04."
            });
            Assert.Equal(HttpStatusCode.OK, deactivateCust.StatusCode);

            var submitInactiveCust = await SubmitContractAsync(salesClient, custContract.Id);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, submitInactiveCust.StatusCode);
            Assert.Equal("CUSTOMER_INACTIVE", (await submitInactiveCust.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);
        }
        finally
        {
            await using var cleanupDb = fixture.CreateDbContext();
            if (custContractId.HasValue)
            {
                await cleanupDb.ContractAttachments.Where(a => a.ContractId == custContractId.Value).ExecuteDeleteAsync();
                await cleanupDb.Contracts.Where(c => c.Id == custContractId.Value).ExecuteDeleteAsync();
            }
            await cleanupDb.Customers.Where(c => c.Id == tempCust.Id).ExecuteDeleteAsync();
        }

        // 3. TC-PB09-10: Submit khi loại hồ sơ CONTRACT chưa có quy trình Active -> 404 WORKFLOW_DEFINITION_NOT_FOUND
        var noWfContract = await CreateSubmittableContractAsync(salesClient, "Hợp đồng kiểm thử thiếu quy trình Active");
        await using (var db = fixture.CreateDbContext())
        {
            await db.WorkflowDefinitions
                .Where(w => w.DocumentTypeId == ContractDocumentTypeId && w.IsActive)
                .ExecuteUpdateAsync(s => s.SetProperty(w => w.IsActive, false));
        }
        try
        {
            var submitNoWf = await SubmitContractAsync(salesClient, noWfContract.Id);
            Assert.Equal(HttpStatusCode.NotFound, submitNoWf.StatusCode);
            Assert.Equal("WORKFLOW_DEFINITION_NOT_FOUND", (await submitNoWf.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);
        }
        finally
        {
            await using var restoreDb = fixture.CreateDbContext();
            await restoreDb.WorkflowDefinitions
                .Where(w => w.Id == DefaultContractWorkflowId)
                .ExecuteUpdateAsync(s => s.SetProperty(w => w.IsActive, true));
        }

        // 4. TC-PB10-20: Duyệt instanceId không tồn tại -> 404 WORKFLOW_INSTANCE_NOT_FOUND
        var missingInstResp = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{Guid.NewGuid()}/steps/{Guid.NewGuid()}/approve",
            new ApprovalDecisionRequest { Comment = "Không tồn tại" });
        Assert.Equal(HttpStatusCode.NotFound, missingInstResp.StatusCode);
        Assert.Equal("WORKFLOW_INSTANCE_NOT_FOUND", (await missingInstResp.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);

        // 5 & 6. TC-PB10-13 (Từ chối ở Bước 2 tuần tự) & TC-PB10-09 (Thử duyệt bước trên phiên đã kết thúc -> 409)
        var step2RejectContract = await CreateSubmittableContractAsync(salesClient, "Hợp đồng kiểm thử từ chối Bước 2");
        var sub2 = (await (await SubmitContractAsync(salesClient, step2RejectContract.Id))
            .Content.ReadFromJsonAsync<SubmitContractResponse>(TestData.Json))!;

        var okStep1 = await legalClient.PostAsJsonAsync(
            $"/api/approvals/instances/{sub2.WorkflowInstance.Id}/steps/{sub2.WorkflowInstance.Steps[0].Id}/approve",
            new ApprovalDecisionRequest { Comment = "Pháp chế đồng ý Bước 1." });
        Assert.Equal(HttpStatusCode.OK, okStep1.StatusCode);

        var rejectStep2 = await managerClient.PostAsJsonAsync(
            $"/api/approvals/instances/{sub2.WorkflowInstance.Id}/steps/{sub2.WorkflowInstance.Steps[1].Id}/reject",
            new ApprovalDecisionRequest { Comment = "Ban Giám đốc từ chối ở Bước 2 do biên lợi nhuận thấp." });
        Assert.Equal(HttpStatusCode.OK, rejectStep2.StatusCode);
        var rejStep2Result = (await rejectStep2.Content.ReadFromJsonAsync<ApprovalActionResultResponse>(TestData.Json))!;
        Assert.Equal(ContractStatusConstants.Rejected, rejStep2Result.DocumentStatus);
        Assert.Equal(WorkflowStepStatuses.Approved, rejStep2Result.WorkflowInstance.Steps[0].Status);
        Assert.Equal(WorkflowStepStatuses.Rejected, rejStep2Result.WorkflowInstance.Steps[1].Status);

        // TC-PB10-09: Cố duyệt lại trên phiên đã kết thúc -> 409 APPROVAL_STEP_NOT_ACTIONABLE
        var actOnClosed = await managerClient.PostAsJsonAsync(
            $"/api/approvals/instances/{sub2.WorkflowInstance.Id}/steps/{sub2.WorkflowInstance.Steps[1].Id}/approve",
            new ApprovalDecisionRequest { Comment = "Cố duyệt sau khi đã kết thúc" });
        Assert.Equal(HttpStatusCode.Conflict, actOnClosed.StatusCode);
        Assert.Equal("APPROVAL_STEP_NOT_ACTIONABLE", (await actOnClosed.Content.ReadFromJsonAsync<ProblemDto>(TestData.Json))!.ErrorCode);
    }

    private static async Task SetContractLifecycleStateAsync(
        ApplicationDbContext db,
        Guid contractId,
        string status,
        DateOnly effectiveFrom,
        DateOnly effectiveTo)
    {
        await db.Contracts
            .Where(c => c.Id == contractId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Status, status)
                .SetProperty(c => c.EffectiveFrom, effectiveFrom)
                .SetProperty(c => c.EffectiveTo, effectiveTo));
    }

    private sealed class FixedDateTimeProvider(DateTime utcNow) : IDateTimeProvider
    {
        private readonly SystemDateTimeProvider inner = new();
        public DateTime UtcNow => utcNow;
        public DateOnly TodayVietnam => DateOnly.FromDateTime(inner.ToVietnamTime(utcNow));
        public DateTime ToVietnamTime(DateTime utcDateTime) => inner.ToVietnamTime(utcDateTime);
        public DateTime StartOfVietnamDayUtc(DateOnly vietnamDate) => inner.StartOfVietnamDayUtc(vietnamDate);
        public DateTime EndOfVietnamDayUtc(DateOnly vietnamDate) => inner.EndOfVietnamDayUtc(vietnamDate);
    }

    private sealed class AnonymousCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => null;
        public string? EmployeeCode => null;
        public string? Username => null;
        public string? FullName => null;
        public string? Role => null;
        public string ActorDisplay => AuditActionConstants.SystemActors.BackgroundJobName;
        public string? TraceId => null;
        public bool IsAuthenticated => false;
    }

    private sealed class FailingDeliveryChannel(string errorMessage) : INotificationDeliveryChannel
    {
        public Task DeliverAsync(NotificationDraft draft, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(errorMessage);
    }
}
