using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.ActualVolumes;
using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.DTOs.PriceLists;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AbcBusinessManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class Sprint05PriceListsAndActualVolumesTests(ApiDatabaseFixture fixture)
{
    private static readonly Guid AccountingUserId = Guid.Parse("22222222-2222-2222-2222-222222222204");
    private static readonly Guid DirectorAUserId = Guid.Parse("22222222-2222-2222-2222-222222222206");
    private static readonly Guid DirectorBUserId = Guid.Parse("22222222-2222-2222-2222-222222222207");

    private async Task<ContractDto> CreateActiveContractAsync(
        HttpClient salesClient,
        string name,
        string effectiveFrom = "2026-01-01",
        string effectiveTo = "2027-12-31")
    {
        var resp = await salesClient.PostAsJsonAsync("/api/contracts", new
        {
            contractName = name,
            customerId = TestData.ActiveCustomerId,
            effectiveFrom,
            effectiveTo,
            contractValue = 250_000_000m,
            currency = "VND",
            paymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày kể từ ngày xuất hóa đơn.",
            serviceTerms = "Dịch vụ vận chuyển container, lưu kho và khai thác cảng trọn gói."
        });
        resp.EnsureSuccessStatusCode();
        var contract = (await resp.Content.ReadFromJsonAsync<ContractDto>(TestData.Json))!;

        var pdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\n%Sprint 05 test attachment\n%%EOF\n");
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(pdfBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(content, "files", "ho-so-s05.pdf");
        var uploadResp = await salesClient.PostAsync($"/api/contracts/{contract.Id}/attachments", form);
        Assert.Equal(HttpStatusCode.Created, uploadResp.StatusCode);

        await using var db = fixture.CreateDbContext();
        await db.Contracts
            .Where(c => c.Id == contract.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ContractStatusConstants.Active));

        return contract;
    }

    private static async Task<HttpResponseMessage> SubmitPriceListHttpAsync(
        HttpClient client,
        Guid priceListId,
        string? idempotencyKey = null,
        SubmitPriceListRequest? body = null)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"/api/price-lists/{priceListId}/submit");
        req.Headers.Add("Idempotency-Key", idempotencyKey ?? $"pl-sub-{Guid.NewGuid():N}");
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(req);
    }

    private static CreatePriceListRequest BuildSamplePriceListRequest(
        Guid? contractId,
        string name,
        string serviceCategory = ServiceCategories.ContainerOps,
        DateOnly? validFrom = null,
        DateOnly? validTo = null)
    {
        var from = validFrom ?? new DateOnly(2026, 1, 1);
        var to = validTo ?? new DateOnly(2027, 12, 31);
        return new CreatePriceListRequest
        {
            Name = name,
            ScopeType = contractId.HasValue ? PriceListScopeTypes.Contract : PriceListScopeTypes.Customer,
            CustomerId = TestData.ActiveCustomerId,
            ContractId = contractId,
            ServiceCategory = serviceCategory,
            ValidFrom = from,
            ValidTo = to,
            Notes = "Bảng giá kiểm thử tích hợp Sprint 05",
            Items =
            [
                new PriceListItemInput
                {
                    ServiceCode = "DV-CONT-20",
                    ServiceName = "Khai thác container 20ft",
                    UnitOfMeasure = UnitOfMeasures.Container,
                    UnitPrice = 1_200_000m,
                    VatRate = 8m
                },
                new PriceListItemInput
                {
                    ServiceCode = "DV-CONT-40",
                    ServiceName = "Khai thác container 40ft",
                    UnitOfMeasure = UnitOfMeasures.Container,
                    UnitPrice = 1_950_000m,
                    VatRate = 8m
                }
            ]
        };
    }

    [Fact]
    public async Task Pb16AndPb17_FullPriceListLifecycle_Approval_RejectedEditResubmit_VersionSupersede_AndBillingLock()
    {
        using var sales = fixture.CreateSalesClient();
        using var ops = await fixture.CreateAuthenticatedClientAsync("binh.tran", "Ops@123");
        using var acc = await fixture.CreateAuthenticatedClientAsync("chi.le", "Acc@123");
        using var director = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");

        var contract = await CreateActiveContractAsync(sales, "Hợp đồng kiểm thử Bảng giá PB-16/17");

        // 1. RBAC: Operations bị chặn tạo bảng giá (403)
        var forbiddenResp = await ops.PostAsJsonAsync(
            "/api/price-lists",
            BuildSamplePriceListRequest(contract.Id, "Bảng giá sai quyền"));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        // 2. Service catalog trả đầy đủ 4 nhóm, 5 đơn vị đo & dịch vụ chuẩn
        var catalog = await sales.GetFromJsonAsync<ServiceCatalogResponse>("/api/price-lists/service-catalog", TestData.Json);
        Assert.NotNull(catalog);
        Assert.Equal(4, catalog!.ServiceCategories.Count);
        Assert.Equal(5, catalog.UnitsOfMeasure.Count);

        // 3. Tạo v1 (01/01/2026 - 31/12/2027)
        var createResp = await sales.PostAsJsonAsync(
            "/api/price-lists",
            BuildSamplePriceListRequest(contract.Id, "Bảng giá Container 2026 v1"));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var plV1 = (await createResp.Content.ReadFromJsonAsync<PriceListDetailResponse>(TestData.Json))!;
        Assert.StartsWith("BG-", plV1.PriceListCode);
        Assert.Equal(PriceListStatusConstants.Draft, plV1.Status);
        Assert.Equal(1, plV1.VersionNumber);
        Assert.Equal(plV1.Id, plV1.RootPriceListId);
        Assert.Equal(2, plV1.Items.Count);

        // 4. Submit kèm Idempotency-Key -> lần 1 201, lần 2 200 idempotent replay
        var idemKey = $"pl-idem-{Guid.NewGuid():N}";
        var sub1 = await SubmitPriceListHttpAsync(sales, plV1.Id, idemKey);
        Assert.Equal(HttpStatusCode.Created, sub1.StatusCode);
        var sub1Body = (await sub1.Content.ReadFromJsonAsync<SubmitPriceListResponse>(TestData.Json))!;
        Assert.False(sub1Body.IsIdempotentReplay);
        Assert.Equal(PriceListStatusConstants.Submitted, sub1Body.PriceListStatus);

        var sub2 = await SubmitPriceListHttpAsync(sales, plV1.Id, idemKey);
        Assert.Equal(HttpStatusCode.OK, sub2.StatusCode);
        var sub2Body = (await sub2.Content.ReadFromJsonAsync<SubmitPriceListResponse>(TestData.Json))!;
        Assert.True(sub2Body.IsIdempotentReplay);

        // 5. Hộp duyệt của Kế toán hiển thị ValueSummaryLabel = "2 hạng mục giá"
        var pendingAcc = await acc.GetFromJsonAsync<PagedResult<PendingApprovalItemResponse>>(
            "/api/approvals/pending?documentTypeCode=PRICE_LIST",
            TestData.Json);
        Assert.NotNull(pendingAcc);
        var pendingPl = Assert.Single(pendingAcc!.Items, x => x.DocumentId == plV1.Id);
        Assert.Null(pendingPl.ContractValue);
        Assert.Equal("2 hạng mục giá", pendingPl.ValueSummaryLabel);

        // 6. PRC-06: Kế toán Reject ở Vòng 1 -> Sales sửa (Rejected -> Draft) -> gửi duyệt lại Vòng 2
        var rejectResp = await acc.PostAsJsonAsync(
            $"/api/approvals/instances/{pendingPl.WorkflowInstanceId}/steps/{pendingPl.StepInstanceId}/reject",
            new ApprovalDecisionRequest { Comment = "Đơn giá container 40ft cần điều chỉnh theo biểu cước cảng mới." });
        Assert.Equal(HttpStatusCode.OK, rejectResp.StatusCode);

        var afterReject = (await sales.GetFromJsonAsync<PriceListDetailResponse>($"/api/price-lists/{plV1.Id}", TestData.Json))!;
        Assert.Equal(PriceListStatusConstants.Rejected, afterReject.Status);
        Assert.True(afterReject.CanEdit);

        var updateAfterReject = await sales.PutAsJsonAsync($"/api/price-lists/{plV1.Id}", new UpdatePriceListRequest
        {
            Name = "Bảng giá Container 2026 v1 (đã cập nhật đơn giá)",
            ScopeType = PriceListScopeTypes.Contract,
            CustomerId = TestData.ActiveCustomerId,
            ContractId = contract.Id,
            ServiceCategory = ServiceCategories.ContainerOps,
            ValidFrom = new DateOnly(2026, 1, 1),
            ValidTo = new DateOnly(2027, 12, 31),
            ExpectedRowVersion = afterReject.RowVersion,
            Items =
            [
                new PriceListItemInput
                {
                    ServiceCode = "DV-CONT-20",
                    ServiceName = "Khai thác container 20ft",
                    UnitOfMeasure = UnitOfMeasures.Container,
                    UnitPrice = 1_250_000m,
                    VatRate = 8m
                },
                new PriceListItemInput
                {
                    ServiceCode = "DV-CONT-40",
                    ServiceName = "Khai thác container 40ft",
                    UnitOfMeasure = UnitOfMeasures.Container,
                    UnitPrice = 2_050_000m,
                    VatRate = 8m
                }
            ]
        });
        Assert.Equal(HttpStatusCode.OK, updateAfterReject.StatusCode);
        var updatedV1 = (await updateAfterReject.Content.ReadFromJsonAsync<PriceListDetailResponse>(TestData.Json))!;
        Assert.Equal(PriceListStatusConstants.Draft, updatedV1.Status);

        // Gửi duyệt Vòng 2 -> Kế toán duyệt -> Ban Giám đốc duyệt -> chuyển thẳng Effective (do validFrom <= today <= validTo)
        var subRound2 = await SubmitPriceListHttpAsync(sales, plV1.Id);
        Assert.Equal(HttpStatusCode.Created, subRound2.StatusCode);
        var r2 = (await subRound2.Content.ReadFromJsonAsync<SubmitPriceListResponse>(TestData.Json))!;

        var step1 = r2.WorkflowInstance.Steps.Single(s => s.StepOrder == 1);
        var step2 = r2.WorkflowInstance.Steps.Single(s => s.StepOrder == 2);

        var app1 = await acc.PostAsJsonAsync(
            $"/api/approvals/instances/{r2.WorkflowInstance.Id}/steps/{step1.Id}/approve",
            new ApprovalDecisionRequest { Comment = "Đã kiểm tra đơn giá phù hợp." });
        Assert.Equal(HttpStatusCode.OK, app1.StatusCode);

        var app2 = await director.PostAsJsonAsync(
            $"/api/approvals/instances/{r2.WorkflowInstance.Id}/steps/{step2.Id}/approve",
            new ApprovalDecisionRequest { Comment = "Phê duyệt ban hành bảng giá." });
        Assert.Equal(HttpStatusCode.OK, app2.StatusCode);

        var v1Effective = (await sales.GetFromJsonAsync<PriceListDetailResponse>($"/api/price-lists/{plV1.Id}", TestData.Json))!;
        Assert.Equal(PriceListStatusConstants.Effective, v1Effective.Status);
        Assert.NotNull(v1Effective.EffectiveAt);

        // Kiểm tra không phát spam kép price_list.activated khi duyệt bước cuối chuyển thẳng Effective
        await using (var dbCheck = fixture.CreateDbContext())
        {
            var activatedOutboxCount = await dbCheck.OutboxEvents
                .CountAsync(o => o.AggregateId == plV1.Id && o.EventType == OutboxEventTypes.PriceListActivated);
            Assert.Equal(0, activatedOutboxCount);
        }

        // Kiểm tra ApprovalProgress lưu đủ 2 vòng duyệt (Vòng 1 Rejected + Vòng 2 Approved)
        var progress = await sales.GetFromJsonAsync<DocumentApprovalProgressResponse>(
            $"/api/approvals/progress?documentTypeCode=PRICE_LIST&documentId={plV1.Id}",
            TestData.Json);
        Assert.NotNull(progress);
        Assert.Equal(2, progress!.TotalRounds);

        // 7. PRC-03: Chặn tạo bảng giá độc lập mới bị chồng khoảng hiệu lực -> 409 PRICE_LIST_OVERLAP_CONFLICT
        var overlapResp = await sales.PostAsJsonAsync(
            "/api/price-lists",
            BuildSamplePriceListRequest(
                contract.Id,
                "Bảng giá độc lập chồng lấn",
                ServiceCategories.ContainerOps,
                new DateOnly(2026, 6, 1),
                new DateOnly(2026, 12, 31)));
        Assert.Equal(HttpStatusCode.Conflict, overlapResp.StatusCode);
        Assert.Contains("PRICE_LIST_OVERLAP_CONFLICT", await overlapResp.Content.ReadAsStringAsync());

        // 8. PRC-04: Tạo phiên bản v2 hiệu lực từ 01/07/2026 - 31/12/2027, chặn mở thêm phiên bản song song
        var newVerResp = await sales.PostAsJsonAsync($"/api/price-lists/{plV1.Id}/new-version", new CreatePriceListVersionRequest
        {
            ValidFrom = new DateOnly(2026, 7, 1),
            ValidTo = new DateOnly(2027, 12, 31),
            Notes = "Điều chỉnh đơn giá từ nửa cuối 2026"
        });
        Assert.Equal(HttpStatusCode.Created, newVerResp.StatusCode);
        var plV2 = (await newVerResp.Content.ReadFromJsonAsync<PriceListDetailResponse>(TestData.Json))!;
        Assert.Equal(2, plV2.VersionNumber);
        Assert.Equal(plV1.Id, plV2.RootPriceListId);
        Assert.Equal(plV1.Id, plV2.ParentPriceListId);
        Assert.False(plV2.IsReferencedByBilling);

        var openConflictResp = await sales.PostAsJsonAsync($"/api/price-lists/{plV1.Id}/new-version", new CreatePriceListVersionRequest());
        Assert.Equal(HttpStatusCode.Conflict, openConflictResp.StatusCode);
        Assert.Contains("PRICE_LIST_OPEN_VERSION_EXISTS", await openConflictResp.Content.ReadAsStringAsync());

        // Duyệt v2 -> chuyển Effective (do 01/07/2026 <= 25/12/2026 <= 31/12/2027), không nổ 23P01, v1 chuyển Superseded & cắt valid_to = 30/06/2026
        var subV2 = await SubmitPriceListHttpAsync(sales, plV2.Id);
        Assert.Equal(HttpStatusCode.Created, subV2.StatusCode);
        var v2Inst = (await subV2.Content.ReadFromJsonAsync<SubmitPriceListResponse>(TestData.Json))!.WorkflowInstance;
        var v2S1 = v2Inst.Steps.Single(s => s.StepOrder == 1);
        var v2S2 = v2Inst.Steps.Single(s => s.StepOrder == 2);
        Assert.Equal(HttpStatusCode.OK, (await acc.PostAsJsonAsync($"/api/approvals/instances/{v2Inst.Id}/steps/{v2S1.Id}/approve", new ApprovalDecisionRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await director.PostAsJsonAsync($"/api/approvals/instances/{v2Inst.Id}/steps/{v2S2.Id}/approve", new ApprovalDecisionRequest())).StatusCode);

        var v1AfterSuperseded = (await sales.GetFromJsonAsync<PriceListDetailResponse>($"/api/price-lists/{plV1.Id}", TestData.Json))!;
        var v2AfterEffective = (await sales.GetFromJsonAsync<PriceListDetailResponse>($"/api/price-lists/{plV2.Id}", TestData.Json))!;
        Assert.Equal(PriceListStatusConstants.Superseded, v1AfterSuperseded.Status);
        Assert.Equal(new DateOnly(2026, 6, 30), v1AfterSuperseded.ValidTo);
        Assert.Equal(PriceListStatusConstants.Effective, v2AfterEffective.Status);

        // 9. PRC-05 (Kiểm chứng sớm): đánh dấu is_referenced_by_billing = true -> chặn PUT & DELETE (422 PRICE_LIST_BILLING_LOCKED), vẫn cho new-version (reset false)
        await using (var dbBilling = fixture.CreateDbContext())
        {
            await dbBilling.PriceLists
                .Where(p => p.Id == plV2.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsReferencedByBilling, true));
        }

        var billingPutResp = await sales.PutAsJsonAsync($"/api/price-lists/{plV2.Id}", new UpdatePriceListRequest
        {
            Name = "Thử sửa bảng giá đã tính phí",
            ScopeType = PriceListScopeTypes.Contract,
            CustomerId = TestData.ActiveCustomerId,
            ContractId = contract.Id,
            ServiceCategory = ServiceCategories.ContainerOps,
            ValidFrom = new DateOnly(2026, 7, 1),
            ValidTo = new DateOnly(2027, 12, 31),
            Items = [new PriceListItemInput { ServiceCode = "DV-CONT-20", ServiceName = "Test", UnitOfMeasure = "CONTAINER", UnitPrice = 1_000_000m, VatRate = 8m }]
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, billingPutResp.StatusCode);
        Assert.Contains("PRICE_LIST_BILLING_LOCKED", await billingPutResp.Content.ReadAsStringAsync());

        var billingDelResp = await sales.DeleteAsync($"/api/price-lists/{plV2.Id}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, billingDelResp.StatusCode);
        Assert.Contains("PRICE_LIST_BILLING_LOCKED", await billingDelResp.Content.ReadAsStringAsync());

        var v3Resp = await sales.PostAsJsonAsync($"/api/price-lists/{plV2.Id}/new-version", new CreatePriceListVersionRequest
        {
            ValidFrom = new DateOnly(2027, 1, 1),
            ValidTo = new DateOnly(2027, 12, 31)
        });
        Assert.Equal(HttpStatusCode.Created, v3Resp.StatusCode);
        var plV3 = (await v3Resp.Content.ReadFromJsonAsync<PriceListDetailResponse>(TestData.Json))!;
        Assert.Equal(3, plV3.VersionNumber);
        Assert.False(plV3.IsReferencedByBilling);

        // Xóa bản nháp v3 thành công (204)
        var delV3Resp = await sales.DeleteAsync($"/api/price-lists/{plV3.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delV3Resp.StatusCode);
    }

    [Fact]
    public async Task Pb16_Concurrency_TaskWhenAll_TwoOverlappingPriceListsApproveSimultaneously_OnlyOneBecomesEffective()
    {
        using var sales = fixture.CreateSalesClient();
        using var acc = await fixture.CreateAuthenticatedClientAsync("chi.le", "Acc@123");
        using var dirA = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");
        using var dirB = await fixture.CreateAuthenticatedClientAsync("lan.nguyen", "Director@123");

        var contract = await CreateActiveContractAsync(sales, "Hợp đồng kiểm thử cạnh tranh đồng thời PRC-03");

        // Tạo 2 bảng giá độc lập ở trạng thái Draft cùng phạm vi/nhóm dịch vụ & chồng ngày (chưa cái nào Effective/Approved nên cả 2 đều Submit được)
        var plA = (await (await sales.PostAsJsonAsync(
            "/api/price-lists",
            BuildSamplePriceListRequest(contract.Id, "Bảng giá tranh chấp A", ServiceCategories.Warehousing))).Content
            .ReadFromJsonAsync<PriceListDetailResponse>(TestData.Json))!;
        var plB = (await (await sales.PostAsJsonAsync(
            "/api/price-lists",
            BuildSamplePriceListRequest(contract.Id, "Bảng giá tranh chấp B", ServiceCategories.Warehousing))).Content
            .ReadFromJsonAsync<PriceListDetailResponse>(TestData.Json))!;

        // Gửi duyệt cả 2 cùng lúc (A giao Bước 2 cho dirA, B giao Bước 2 cho dirB)
        var subA = (await (await SubmitPriceListHttpAsync(sales, plA.Id, null, new SubmitPriceListRequest
        {
            StepAssignees =
            [
                new StepAssigneeOverrideInput { StepOrder = 1, AssigneeUserId = AccountingUserId },
                new StepAssigneeOverrideInput { StepOrder = 2, AssigneeUserId = DirectorAUserId }
            ]
        })).Content.ReadFromJsonAsync<SubmitPriceListResponse>(TestData.Json))!;

        var subB = (await (await SubmitPriceListHttpAsync(sales, plB.Id, null, new SubmitPriceListRequest
        {
            StepAssignees =
            [
                new StepAssigneeOverrideInput { StepOrder = 1, AssigneeUserId = AccountingUserId },
                new StepAssigneeOverrideInput { StepOrder = 2, AssigneeUserId = DirectorBUserId }
            ]
        })).Content.ReadFromJsonAsync<SubmitPriceListResponse>(TestData.Json))!;

        // Kế toán duyệt Bước 1 cho cả A và B
        var aS1 = subA.WorkflowInstance.Steps.Single(s => s.StepOrder == 1);
        var bS1 = subB.WorkflowInstance.Steps.Single(s => s.StepOrder == 1);
        Assert.Equal(HttpStatusCode.OK, (await acc.PostAsJsonAsync($"/api/approvals/instances/{subA.WorkflowInstance.Id}/steps/{aS1.Id}/approve", new ApprovalDecisionRequest())).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await acc.PostAsJsonAsync($"/api/approvals/instances/{subB.WorkflowInstance.Id}/steps/{bS1.Id}/approve", new ApprovalDecisionRequest())).StatusCode);

        // Chạy đồng thời Bước 2 (Task.WhenAll) cho A và B
        var aS2 = subA.WorkflowInstance.Steps.Single(s => s.StepOrder == 2);
        var bS2 = subB.WorkflowInstance.Steps.Single(s => s.StepOrder == 2);

        var taskA = dirA.PostAsJsonAsync($"/api/approvals/instances/{subA.WorkflowInstance.Id}/steps/{aS2.Id}/approve", new ApprovalDecisionRequest());
        var taskB = dirB.PostAsJsonAsync($"/api/approvals/instances/{subB.WorkflowInstance.Id}/steps/{bS2.Id}/approve", new ApprovalDecisionRequest());
        var responses = await Task.WhenAll(taskA, taskB);

        var okCount = responses.Count(r => r.StatusCode == HttpStatusCode.OK);
        var conflictCount = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(1, okCount);
        Assert.Equal(1, conflictCount);

        var conflictBody = await responses.Single(r => r.StatusCode == HttpStatusCode.Conflict).Content.ReadAsStringAsync();
        Assert.Contains("PRICE_LIST_OVERLAP_CONFLICT", conflictBody);

        await using var db = fixture.CreateDbContext();
        var effectiveCount = await db.PriceLists.CountAsync(p =>
            p.ContractId == contract.Id &&
            p.ServiceCategory == ServiceCategories.Warehousing &&
            p.Status == PriceListStatusConstants.Effective);
        Assert.Equal(1, effectiveCount);
    }

    [Fact]
    public async Task Pb18AndPb19_ActualVolumeWorkflow_Lock_UnlockSpecial_OutboxNotification_AndConcurrency()
    {
        using var sales = fixture.CreateSalesClient();
        using var ops = await fixture.CreateAuthenticatedClientAsync("binh.tran", "Ops@123");
        using var acc = await fixture.CreateAuthenticatedClientAsync("chi.le", "Acc@123");
        using var director = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");

        var contract = await CreateActiveContractAsync(
            sales,
            "Hợp đồng kiểm thử Sản lượng thực tế PB-18/19",
            "2026-12-05",
            "2027-06-30");

        // 1. RBAC: Sales bị chặn tạo sản lượng (403)
        var forbiddenSales = await sales.PostAsJsonAsync("/api/actual-volumes", new CreateActualVolumeRequest
        {
            ContractId = contract.Id,
            BillingPeriod = "2026-12",
            PeriodFrom = new DateOnly(2026, 12, 5),
            PeriodTo = new DateOnly(2026, 12, 31),
            Items = [new ActualVolumeItemInput { ServiceCode = "DV-CONT-20", ServiceName = "Container 20ft", ServiceCategory = "CONTAINER_OPS", UnitOfMeasure = "CONTAINER", Quantity = 10 }]
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenSales.StatusCode);

        // 2. Chặn khoảng ngày vượt ngoài giao tháng & hiệu lực hợp đồng (hợp đồng bắt đầu 05/12 -> 01/12 bị chặn 422)
        var outOfBounds = await ops.PostAsJsonAsync("/api/actual-volumes", new CreateActualVolumeRequest
        {
            ContractId = contract.Id,
            BillingPeriod = "2026-12",
            PeriodFrom = new DateOnly(2026, 12, 1),
            PeriodTo = new DateOnly(2026, 12, 31),
            Items = [new ActualVolumeItemInput { ServiceCode = "DV-CONT-20", ServiceName = "Container 20ft", ServiceCategory = "CONTAINER_OPS", UnitOfMeasure = "CONTAINER", Quantity = 10 }]
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, outOfBounds.StatusCode);

        // 3. Tạo kỳ 2026-12 hợp lệ (05/12 - 31/12) -> 201 Created, mã SL-YYYY-NNN
        var createResp = await ops.PostAsJsonAsync("/api/actual-volumes", new CreateActualVolumeRequest
        {
            ContractId = contract.Id,
            BillingPeriod = "2026-12",
            PeriodFrom = new DateOnly(2026, 12, 5),
            PeriodTo = new DateOnly(2026, 12, 31),
            Notes = "Sản lượng thực tế tháng 12/2026",
            Items =
            [
                new ActualVolumeItemInput
                {
                    ServiceCode = "DV-CONT-20",
                    ServiceName = "Khai thác container 20ft",
                    ServiceCategory = ServiceCategories.ContainerOps,
                    UnitOfMeasure = UnitOfMeasures.Container,
                    Quantity = 45m,
                    OperationDate = new DateOnly(2026, 12, 15),
                    ReferenceNo = "PX-2026-01"
                },
                new ActualVolumeItemInput
                {
                    ServiceCode = "DV-BX-TON",
                    ServiceName = "Bốc xếp hàng rời",
                    ServiceCategory = ServiceCategories.Handling,
                    UnitOfMeasure = UnitOfMeasures.Ton,
                    Quantity = 120.5m,
                    OperationDate = new DateOnly(2026, 12, 20),
                    ReferenceNo = "PX-2026-02"
                }
            ]
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var vol = (await createResp.Content.ReadFromJsonAsync<ActualVolumeDetailResponse>(TestData.Json))!;
        Assert.StartsWith("SL-", vol.VolumeCode);
        Assert.Equal(ActualVolumeStatusConstants.Draft, vol.Status);

        // Chặn tạo trùng kỳ 2026-12 -> 409 ACTUAL_VOLUME_PERIOD_EXISTS
        var dupPeriod = await ops.PostAsJsonAsync("/api/actual-volumes", new CreateActualVolumeRequest
        {
            ContractId = contract.Id,
            BillingPeriod = "2026-12",
            PeriodFrom = new DateOnly(2026, 12, 5),
            PeriodTo = new DateOnly(2026, 12, 31),
            Items = [new ActualVolumeItemInput { ServiceCode = "DV-CONT-20", ServiceName = "Test", ServiceCategory = "CONTAINER_OPS", UnitOfMeasure = "CONTAINER", Quantity = 5 }]
        });
        Assert.Equal(HttpStatusCode.Conflict, dupPeriod.StatusCode);
        Assert.Contains("ACTUAL_VOLUME_PERIOD_EXISTS", await dupPeriod.Content.ReadAsStringAsync());

        // Chặn khóa thẳng từ Draft -> 422
        var prematureLock = await ops.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/lock", new ActualVolumeTransitionRequest());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, prematureLock.StatusCode);

        // Chỉnh sửa bản ghi Draft thành công -> 200 OK, cập nhật danh mục dòng & tăng RowVersion
        var updateDraftResp = await ops.PutAsJsonAsync($"/api/actual-volumes/{vol.Id}", new UpdateActualVolumeRequest
        {
            PeriodFrom = new DateOnly(2026, 12, 5),
            PeriodTo = new DateOnly(2026, 12, 31),
            Notes = "Sản lượng thực tế tháng 12/2026 (đã rà soát chứng từ hiện trường)",
            ExpectedRowVersion = vol.RowVersion,
            Items =
            [
                new ActualVolumeItemInput
                {
                    ServiceCode = "DV-CONT-20",
                    ServiceName = "Khai thác container 20ft",
                    ServiceCategory = ServiceCategories.ContainerOps,
                    UnitOfMeasure = UnitOfMeasures.Container,
                    Quantity = 48m,
                    OperationDate = new DateOnly(2026, 12, 16),
                    ReferenceNo = "PX-2026-01A"
                },
                new ActualVolumeItemInput
                {
                    ServiceCode = "DV-BX-TON",
                    ServiceName = "Bốc xếp hàng rời",
                    ServiceCategory = ServiceCategories.Handling,
                    UnitOfMeasure = UnitOfMeasures.Ton,
                    Quantity = 125.5m,
                    OperationDate = new DateOnly(2026, 12, 20),
                    ReferenceNo = "PX-2026-02"
                }
            ]
        });
        Assert.Equal(HttpStatusCode.OK, updateDraftResp.StatusCode);
        vol = (await updateDraftResp.Content.ReadFromJsonAsync<ActualVolumeDetailResponse>(TestData.Json))!;
        Assert.Equal(2, vol.Items.Count);
        Assert.Contains(vol.Items, i => i.ServiceCode == "DV-CONT-20" && i.Quantity == 48m);
        Assert.Equal(2, vol.RowVersion);

        // 4. Concurrency Task.WhenAll (PAY-02): PUT và Reconcile chạy song song cùng RowVersion -> chỉ 1 thành công
        var concurrentPut = ops.PutAsJsonAsync($"/api/actual-volumes/{vol.Id}", new UpdateActualVolumeRequest
        {
            PeriodFrom = new DateOnly(2026, 12, 5),
            PeriodTo = new DateOnly(2026, 12, 31),
            ExpectedRowVersion = vol.RowVersion,
            Items = [new ActualVolumeItemInput { ServiceCode = "DV-CONT-20", ServiceName = "Container 20ft", ServiceCategory = "CONTAINER_OPS", UnitOfMeasure = "CONTAINER", Quantity = 50m }]
        });
        var concurrentReconcile = acc.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/reconcile", new ActualVolumeTransitionRequest
        {
            ExpectedRowVersion = vol.RowVersion,
            Note = "Kế toán đối soát số liệu song song"
        });
        var raceResults = await Task.WhenAll(concurrentPut, concurrentReconcile);
        Assert.Equal(1, raceResults.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(1, raceResults.Count(r => r.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity));

        // Đưa bản ghi chắc chắn về Reconciled rồi thử Reopen -> Reconcile -> Lock
        var current = (await ops.GetFromJsonAsync<ActualVolumeDetailResponse>($"/api/actual-volumes/{vol.Id}", TestData.Json))!;
        if (current.Status == ActualVolumeStatusConstants.Draft)
        {
            var recResp = await acc.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/reconcile", new ActualVolumeTransitionRequest { ExpectedRowVersion = current.RowVersion });
            Assert.Equal(HttpStatusCode.OK, recResp.StatusCode);
            current = (await recResp.Content.ReadFromJsonAsync<ActualVolumeDetailResponse>(TestData.Json))!;
        }

        var reopenResp = await acc.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/reopen-draft", new ReopenActualVolumeDraftRequest
        {
            Reason = "Kiểm tra lại biên bản cân hàng rời",
            ExpectedRowVersion = current.RowVersion
        });
        Assert.Equal(HttpStatusCode.OK, reopenResp.StatusCode);
        current = (await reopenResp.Content.ReadFromJsonAsync<ActualVolumeDetailResponse>(TestData.Json))!;
        Assert.Equal(ActualVolumeStatusConstants.Draft, current.Status);

        // Giả lập sang đầu tháng sau hợp đồng vừa Expired vẫn cho phép Reconcile & Lock kỳ cuối
        await using (var dbExp = fixture.CreateDbContext())
        {
            await dbExp.Contracts
                .Where(c => c.Id == contract.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ContractStatusConstants.Expired));
        }

        var recFinal = await ops.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/reconcile", new ActualVolumeTransitionRequest { ExpectedRowVersion = current.RowVersion });
        Assert.Equal(HttpStatusCode.OK, recFinal.StatusCode);
        current = (await recFinal.Content.ReadFromJsonAsync<ActualVolumeDetailResponse>(TestData.Json))!;

        var lockResp = await ops.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/lock", new ActualVolumeTransitionRequest { ExpectedRowVersion = current.RowVersion });
        Assert.Equal(HttpStatusCode.OK, lockResp.StatusCode);
        current = (await lockResp.Content.ReadFromJsonAsync<ActualVolumeDetailResponse>(TestData.Json))!;
        Assert.Equal(ActualVolumeStatusConstants.Locked, current.Status);
        Assert.NotNull(current.LockedAt);

        // 5. PAY-02: Đã khóa kỳ -> chặn PUT & DELETE (422 VOLUME_PERIOD_LOCKED)
        var lockedPut = await ops.PutAsJsonAsync($"/api/actual-volumes/{vol.Id}", new UpdateActualVolumeRequest
        {
            PeriodFrom = new DateOnly(2026, 12, 5),
            PeriodTo = new DateOnly(2026, 12, 31),
            Items = [new ActualVolumeItemInput { ServiceCode = "DV-CONT-20", ServiceName = "Test", ServiceCategory = "CONTAINER_OPS", UnitOfMeasure = "CONTAINER", Quantity = 60m }]
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, lockedPut.StatusCode);
        Assert.Contains("VOLUME_PERIOD_LOCKED", await lockedPut.Content.ReadAsStringAsync());

        var lockedDel = await ops.DeleteAsync($"/api/actual-volumes/{vol.Id}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, lockedDel.StatusCode);
        Assert.Contains("VOLUME_PERIOD_LOCKED", await lockedDel.Content.ReadAsStringAsync());

        // 6. Unlock đặc biệt: Operations & Accounting bị chặn 403; lý do ngắn bị 422 VOLUME_UNLOCK_REASON_REQUIRED
        Assert.Equal(HttpStatusCode.Forbidden, (await ops.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/unlock", new UnlockActualVolumeRequest { Reason = "Lý do đủ dài từ Khai thác" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await acc.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/unlock", new UnlockActualVolumeRequest { Reason = "Lý do đủ dài từ Kế toán" })).StatusCode);

        var shortReason = await director.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/unlock", new UnlockActualVolumeRequest { Reason = "Ngắn quá" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, shortReason.StatusCode);
        Assert.Contains("VOLUME_UNLOCK_REASON_REQUIRED", await shortReason.Content.ReadAsStringAsync());

        // Chặn mở khóa khi is_billed = true -> 422 VOLUME_ALREADY_BILLED
        await using (var dbBill = fixture.CreateDbContext())
        {
            await dbBill.ActualVolumeRecords
                .Where(r => r.Id == vol.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsBilled, true));
        }

        var billedUnlock = await director.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/unlock", new UnlockActualVolumeRequest
        {
            Reason = "Yêu cầu mở khóa kỳ đã lập bảng thanh toán"
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, billedUnlock.StatusCode);
        Assert.Contains("VOLUME_ALREADY_BILLED", await billedUnlock.Content.ReadAsStringAsync());

        // Bỏ cờ is_billed và mở khóa hợp lệ bởi Management -> Draft, reset locked/reconciled, phát Outbox actual_volume.unlocked
        await using (var dbUnbill = fixture.CreateDbContext())
        {
            await dbUnbill.ActualVolumeRecords
                .Where(r => r.Id == vol.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsBilled, false));
        }

        var unlockOk = await director.PostAsJsonAsync($"/api/actual-volumes/{vol.Id}/unlock", new UnlockActualVolumeRequest
        {
            Reason = "Điều chỉnh số liệu container theo biên bản đối chiếu hiện trường cảng.",
            ExpectedRowVersion = current.RowVersion
        });
        Assert.Equal(HttpStatusCode.OK, unlockOk.StatusCode);
        var unlocked = (await unlockOk.Content.ReadFromJsonAsync<ActualVolumeDetailResponse>(TestData.Json))!;
        Assert.Equal(ActualVolumeStatusConstants.Draft, unlocked.Status);
        Assert.Null(unlocked.LockedAt);
        Assert.Null(unlocked.LockedBy);
        Assert.Null(unlocked.ReconciledAt);
        Assert.Null(unlocked.ReconciledBy);
        Assert.Equal(1, unlocked.UnlockCount);

        // Rút hết các sự kiện Pending trong Outbox -> Phòng Khai thác (binh.tran) nhận thông báo mở khóa
        using (var scope = fixture.Services.CreateScope())
        {
            var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
            for (var i = 0; i < 15; i++)
            {
                var batch = await processor.ProcessPendingBatchAsync();
                if (batch.ClaimedCount == 0)
                {
                    break;
                }
            }
        }

        var opsNotifications = await ops.GetFromJsonAsync<NotificationPagedResponse>(
            "/api/notifications?page=1&pageSize=20",
            TestData.Json);
        Assert.NotNull(opsNotifications);
        Assert.Contains(opsNotifications!.Items, n =>
            n.EventType == OutboxEventTypes.ActualVolumeUnlocked &&
            n.EntityId == vol.Id);
    }
}
