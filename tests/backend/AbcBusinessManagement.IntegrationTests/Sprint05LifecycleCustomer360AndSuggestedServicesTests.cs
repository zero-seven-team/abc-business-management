using System.Net;
using System.Net.Http.Json;
using AbcBusinessManagement.Application.DTOs.ActualVolumes;
using AbcBusinessManagement.Application.DTOs.Customers;
using AbcBusinessManagement.Application.DTOs.Notifications;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AbcBusinessManagement.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class Sprint05LifecycleCustomer360AndSuggestedServicesTests(ApiDatabaseFixture fixture)
{
    [Theory]
    [InlineData("an.nguyen", "Sales@123")]
    [InlineData("binh.tran", "Ops@123")]
    [InlineData("chi.le", "Acc@123")]
    [InlineData("dung.pham", "Legal@123")]
    [InlineData("huy.vo", "Director@123")]
    public async Task Pb28_DocumentLifecycleRunEndpoint_BlocksAllNonAdminRolesWith403(
        string username,
        string password)
    {
        using var client = await fixture.CreateAuthenticatedClientAsync(username, password);
        var resp = await client.PostAsync("/api/admin/jobs/document-lifecycle/run", null);
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Pb17AndPb28_DocumentLifecycle_HandlesTransitionsSupersedeAndExpiryAlertsIdempotently()
    {
        using var admin = await fixture.CreateAuthenticatedClientAsync("admin", "Admin@123");
        using var sales = fixture.CreateSalesClient();
        using var directorA = await fixture.CreateAuthenticatedClientAsync("huy.vo", "Director@123");
        using var directorB = await fixture.CreateAuthenticatedClientAsync("lan.nguyen", "Director@123");

        var evalDate = new DateOnly(2029, 7, 1);
        var nextEvalDate = new DateOnly(2029, 7, 6);
        var nowUtc = DateTime.UtcNow;
        var seq = Random.Shared.Next(500, 690);

        var cApproveToActiveId = Guid.NewGuid();
        var cExpireId = Guid.NewGuid();
        var cAlert30Id = Guid.NewGuid();
        var cAlert15Id = Guid.NewGuid();
        var cAlert7Id = Guid.NewGuid();
        var cFarOutId = Guid.NewGuid();

        var plV1Id = Guid.NewGuid();
        var plV2Id = Guid.NewGuid();
        var plExpiredId = Guid.NewGuid();
        var plAlert30Id = Guid.NewGuid();
        var plAlert7Id = Guid.NewGuid();

        var cActCode = $"HD-2029-{seq}";
        var cExpCode = $"HD-2029-{seq + 1}";
        var plV1Code = $"BG-2029-{seq}";
        var plV2Code = $"BG-2029-{seq + 1}";
        var plExpCode = $"BG-2029-{seq + 2}";

        await using (var db = fixture.CreateDbContext())
        {
            db.Contracts.AddRange(
                new Contract
                {
                    Id = cApproveToActiveId,
                    ContractCode = cActCode,
                    ContractName = "HĐ Approved kích hoạt đúng ngày 01/07/2029",
                    CustomerId = TestData.ActiveCustomerId,
                    EffectiveFrom = new DateOnly(2029, 7, 1),
                    EffectiveTo = new DateOnly(2030, 6, 30),
                    ContractValue = 200_000_000m,
                    Currency = "VND",
                    PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                    ServiceTerms = "Vận chuyển container trọn gói nội địa.",
                    Status = ContractStatusConstants.Approved,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc
                },
                new Contract
                {
                    Id = cExpireId,
                    ContractCode = cExpCode,
                    ContractName = "HĐ Active hết hạn trước 01/07/2029",
                    CustomerId = TestData.ActiveCustomerId,
                    EffectiveFrom = new DateOnly(2028, 7, 1),
                    EffectiveTo = new DateOnly(2029, 6, 30),
                    ContractValue = 150_000_000m,
                    Currency = "VND",
                    PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                    ServiceTerms = "Khai thác container và xếp dỡ cảng.",
                    Status = ContractStatusConstants.Active,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc
                },
                new Contract
                {
                    Id = cAlert30Id,
                    ContractCode = $"HD-2029-{seq + 2}",
                    ContractName = "HĐ sắp hết hạn mốc 30 ngày (còn 25 ngày)",
                    CustomerId = TestData.ActiveCustomerId,
                    EffectiveFrom = new DateOnly(2029, 1, 1),
                    EffectiveTo = evalDate.AddDays(25),
                    ContractValue = 180_000_000m,
                    Currency = "VND",
                    PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                    ServiceTerms = "Lưu kho tiêu chuẩn theo ngày.",
                    Status = ContractStatusConstants.Active,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc
                },
                new Contract
                {
                    Id = cAlert15Id,
                    ContractCode = $"HD-2029-{seq + 3}",
                    ContractName = "HĐ sắp hết hạn mốc 15 ngày (còn 12 ngày)",
                    CustomerId = TestData.ActiveCustomerId,
                    EffectiveFrom = new DateOnly(2029, 1, 1),
                    EffectiveTo = evalDate.AddDays(12),
                    ContractValue = 220_000_000m,
                    Currency = "VND",
                    PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                    ServiceTerms = "Bốc xếp hàng rời và vận hành thiết bị.",
                    Status = ContractStatusConstants.Active,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc
                },
                new Contract
                {
                    Id = cAlert7Id,
                    ContractCode = $"HD-2029-{seq + 4}",
                    ContractName = "HĐ sắp hết hạn mốc 7 ngày (còn 5 ngày)",
                    CustomerId = TestData.ActiveCustomerId,
                    EffectiveFrom = new DateOnly(2029, 1, 1),
                    EffectiveTo = evalDate.AddDays(5),
                    ContractValue = 350_000_000m,
                    Currency = "VND",
                    PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                    ServiceTerms = "Khai thác nâng hạ container 20ft và 40ft.",
                    Status = ContractStatusConstants.Active,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc
                },
                new Contract
                {
                    Id = cFarOutId,
                    ContractCode = $"HD-2029-{seq + 5}",
                    ContractName = "HĐ còn 45 ngày chưa tới ngưỡng cảnh báo",
                    CustomerId = TestData.ActiveCustomerId,
                    EffectiveFrom = new DateOnly(2029, 1, 1),
                    EffectiveTo = evalDate.AddDays(45),
                    ContractValue = 120_000_000m,
                    Currency = "VND",
                    PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                    ServiceTerms = "Vận chuyển hàng hóa đường bộ nội địa.",
                    Status = ContractStatusConstants.Active,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc
                });

            db.PriceLists.AddRange(
                new PriceList
                {
                    Id = plV1Id,
                    PriceListCode = plV1Code,
                    Name = "Bảng giá vận chuyển v1 (2029)",
                    ScopeType = PriceListScopeTypes.Customer,
                    CustomerId = TestData.ActiveCustomerId,
                    ServiceCategory = ServiceCategories.Transport,
                    VersionNumber = 1,
                    RootPriceListId = plV1Id,
                    ValidFrom = new DateOnly(2029, 1, 1),
                    ValidTo = new DateOnly(2029, 12, 31),
                    Currency = "VND",
                    Status = PriceListStatusConstants.Effective,
                    EffectiveAt = nowUtc.AddMonths(-2),
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc.AddMonths(-2)
                },
                new PriceList
                {
                    Id = plV2Id,
                    PriceListCode = plV2Code,
                    Name = "Bảng giá vận chuyển v2 (hiệu lực từ 01/07/2029, hết hạn sau 11 ngày)",
                    ScopeType = PriceListScopeTypes.Customer,
                    CustomerId = TestData.ActiveCustomerId,
                    ServiceCategory = ServiceCategories.Transport,
                    VersionNumber = 2,
                    ParentPriceListId = plV1Id,
                    RootPriceListId = plV1Id,
                    ValidFrom = new DateOnly(2029, 7, 1),
                    ValidTo = evalDate.AddDays(11), // 2029-07-12 -> 11d (15d Warning) on 01/07; 6d (7d Danger) on 06/07
                    Currency = "VND",
                    Status = PriceListStatusConstants.Approved,
                    ApprovedAt = nowUtc,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc
                },
                new PriceList
                {
                    Id = plExpiredId,
                    PriceListCode = plExpCode,
                    Name = "Bảng giá bốc xếp hết hiệu lực 30/06/2029",
                    ScopeType = PriceListScopeTypes.Customer,
                    CustomerId = TestData.ActiveCustomerId,
                    ServiceCategory = ServiceCategories.Handling,
                    VersionNumber = 1,
                    RootPriceListId = plExpiredId,
                    ValidFrom = new DateOnly(2029, 1, 1),
                    ValidTo = new DateOnly(2029, 6, 30),
                    Currency = "VND",
                    Status = PriceListStatusConstants.Effective,
                    EffectiveAt = nowUtc.AddMonths(-3),
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc.AddMonths(-3)
                },
                new PriceList
                {
                    Id = plAlert30Id,
                    PriceListCode = $"BG-2029-{seq + 3}",
                    Name = "Bảng giá lưu kho sắp hết hạn mốc 30 ngày",
                    ScopeType = PriceListScopeTypes.Customer,
                    CustomerId = TestData.ActiveCustomerId,
                    ServiceCategory = ServiceCategories.Warehousing,
                    VersionNumber = 1,
                    RootPriceListId = plAlert30Id,
                    ValidFrom = new DateOnly(2029, 1, 1),
                    ValidTo = evalDate.AddDays(22),
                    Currency = "VND",
                    Status = PriceListStatusConstants.Effective,
                    EffectiveAt = nowUtc.AddMonths(-1),
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc.AddMonths(-1)
                },
                new PriceList
                {
                    Id = plAlert7Id,
                    PriceListCode = $"BG-2029-{seq + 4}",
                    Name = "Bảng giá container sắp hết hạn mốc 7 ngày",
                    ScopeType = PriceListScopeTypes.Customer,
                    CustomerId = TestData.ActiveCustomerId,
                    ServiceCategory = ServiceCategories.ContainerOps,
                    VersionNumber = 1,
                    RootPriceListId = plAlert7Id,
                    ValidFrom = new DateOnly(2029, 1, 1),
                    ValidTo = evalDate.AddDays(3),
                    Currency = "VND",
                    Status = PriceListStatusConstants.Effective,
                    EffectiveAt = nowUtc.AddMonths(-1),
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc.AddMonths(-1)
                });

            await db.SaveChangesAsync();
        }

        // Lần chạy 1 tại 2029-07-01: chuyển trạng thái HĐ + Bảng giá (v1 Superseded & cắt valid_to = 30/06) + phát cảnh báo 30/15/7
        var run1Resp = await admin.PostAsync($"/api/admin/jobs/document-lifecycle/run?asOfDate={evalDate:yyyy-MM-dd}", null);
        Assert.Equal(HttpStatusCode.OK, run1Resp.StatusCode);
        var run1 = (await run1Resp.Content.ReadFromJsonAsync<DocumentLifecycleRunResult>(TestData.Json))!;
        Assert.True(run1.LockAcquired);
        Assert.Contains(cActCode, run1.ActivatedContractCodes);
        Assert.Contains(cExpCode, run1.ExpiredContractCodes);
        Assert.Contains(plV2Code, run1.ActivatedPriceListCodes);
        Assert.Contains(plV1Code, run1.SupersededPriceListCodes);
        Assert.Contains(plExpCode, run1.ExpiredPriceListCodes);
        Assert.True(run1.ExpiringContractAlertCount >= 3);
        Assert.True(run1.ExpiringPriceListAlertCount >= 3);

        await using (var dbCheck = fixture.CreateDbContext())
        {
            var v1Db = await dbCheck.PriceLists.AsNoTracking().SingleAsync(p => p.Id == plV1Id);
            var v2Db = await dbCheck.PriceLists.AsNoTracking().SingleAsync(p => p.Id == plV2Id);
            var expDb = await dbCheck.PriceLists.AsNoTracking().SingleAsync(p => p.Id == plExpiredId);

            Assert.Equal(PriceListStatusConstants.Superseded, v1Db.Status);
            Assert.Equal(new DateOnly(2029, 6, 30), v1Db.ValidTo);
            Assert.Equal(PriceListStatusConstants.Effective, v2Db.Status);
            Assert.Equal(PriceListStatusConstants.Expired, expDb.Status);

            // Xác minh đủ 3 khóa mốc 30d/15d/7d và KHÔNG phát cảnh báo cho HĐ còn 45 ngày
            var expectedKeys = new[]
            {
                DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(DocumentTypeCodes.Contract, cAlert30Id, evalDate.AddDays(25), 30),
                DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(DocumentTypeCodes.Contract, cAlert15Id, evalDate.AddDays(12), 15),
                DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(DocumentTypeCodes.Contract, cAlert7Id, evalDate.AddDays(5), 7),
                DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(DocumentTypeCodes.PriceList, plAlert30Id, evalDate.AddDays(22), 30),
                DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(DocumentTypeCodes.PriceList, plV2Id, evalDate.AddDays(11), 15),
                DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(DocumentTypeCodes.PriceList, plAlert7Id, evalDate.AddDays(3), 7)
            };

            var storedKeys = await dbCheck.OutboxEvents
                .AsNoTracking()
                .Where(o => expectedKeys.Contains(o.IdempotencyKey))
                .Select(o => o.IdempotencyKey)
                .ToListAsync();
            Assert.Equal(expectedKeys.Length, storedKeys.Count);

            var farOutAlertCount = await dbCheck.OutboxEvents
                .AsNoTracking()
                .CountAsync(o => o.AggregateId == cFarOutId && o.EventType == OutboxEventTypes.ContractExpiringSoon);
            Assert.Equal(0, farOutAlertCount);
        }

        // Lần chạy 2 ngay lập tức cùng ngày 2029-07-01 -> 200 OK, KHÔNG nổ 23505, KHÔNG phát trùng cảnh báo
        var run2Resp = await admin.PostAsync($"/api/admin/jobs/document-lifecycle/run?asOfDate={evalDate:yyyy-MM-dd}", null);
        Assert.Equal(HttpStatusCode.OK, run2Resp.StatusCode);
        var run2 = (await run2Resp.Content.ReadFromJsonAsync<DocumentLifecycleRunResult>(TestData.Json))!;
        Assert.True(run2.LockAcquired);
        Assert.Equal(0, run2.ExpiringContractAlertCount);
        Assert.Equal(0, run2.ExpiringPriceListAlertCount);
        Assert.Empty(run2.ActivatedContractCodes);
        Assert.Empty(run2.ActivatedPriceListCodes);

        // Lần chạy 3 sang ngày 2029-07-06: plV2 tiến từ mốc 15d sang mốc 7d (còn 6 ngày) -> phát mới đúng cảnh báo 7d
        var run3Resp = await admin.PostAsync($"/api/admin/jobs/document-lifecycle/run?asOfDate={nextEvalDate:yyyy-MM-dd}", null);
        Assert.Equal(HttpStatusCode.OK, run3Resp.StatusCode);
        var run3 = (await run3Resp.Content.ReadFromJsonAsync<DocumentLifecycleRunResult>(TestData.Json))!;
        Assert.True(run3.LockAcquired);
        Assert.True(run3.ExpiringPriceListAlertCount >= 1);

        await using (var dbCheck3 = fixture.CreateDbContext())
        {
            var v2Key7d = DocumentLifecycleService.BuildExpiryAlertIdempotencyKey(
                DocumentTypeCodes.PriceList,
                plV2Id,
                evalDate.AddDays(11),
                7);
            Assert.True(await dbCheck3.OutboxEvents.AsNoTracking().AnyAsync(o => o.IdempotencyKey == v2Key7d));
        }

        // Rút toàn bộ Outbox -> xác minh Sales và cả 2 tài khoản Ban Giám đốc Active đều nhận đúng thông báo
        using (var scope = fixture.Services.CreateScope())
        {
            var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
            for (var i = 0; i < 25; i++)
            {
                var batch = await processor.ProcessPendingBatchAsync();
                if (batch.ClaimedCount == 0)
                {
                    break;
                }
            }
        }

        var salesNotifs = (await sales.GetFromJsonAsync<NotificationPagedResponse>("/api/notifications?page=1&pageSize=100", TestData.Json))!;
        Assert.Contains(salesNotifs.Items, n => n.EventType == OutboxEventTypes.PriceListActivated && n.EntityId == plV2Id);
        Assert.Contains(salesNotifs.Items, n => n.EventType == OutboxEventTypes.PriceListExpired && n.EntityId == plExpiredId);
        Assert.Contains(salesNotifs.Items, n => n.EventType == OutboxEventTypes.ContractExpiringSoon && n.EntityId == cAlert30Id && n.Severity == NotificationSeverities.Info);
        Assert.Contains(salesNotifs.Items, n => n.EventType == OutboxEventTypes.ContractExpiringSoon && n.EntityId == cAlert15Id && n.Severity == NotificationSeverities.Warning);
        Assert.Contains(salesNotifs.Items, n => n.EventType == OutboxEventTypes.ContractExpiringSoon && n.EntityId == cAlert7Id && n.Severity == NotificationSeverities.Danger);

        var dirANotifs = (await directorA.GetFromJsonAsync<NotificationPagedResponse>("/api/notifications?page=1&pageSize=100", TestData.Json))!;
        Assert.Contains(dirANotifs.Items, n => n.EventType == OutboxEventTypes.ContractExpiringSoon && n.EntityId == cAlert7Id);
        Assert.Contains(dirANotifs.Items, n => n.EventType == OutboxEventTypes.PriceListExpiringSoon && n.EntityId == plV2Id);

        var dirBNotifs = (await directorB.GetFromJsonAsync<NotificationPagedResponse>("/api/notifications?page=1&pageSize=100", TestData.Json))!;
        Assert.Contains(dirBNotifs.Items, n => n.EventType == OutboxEventTypes.ContractExpiringSoon && n.EntityId == cAlert7Id);
        Assert.Contains(dirBNotifs.Items, n => n.EventType == OutboxEventTypes.PriceListExpiringSoon && n.EntityId == plV2Id);
    }

    [Fact]
    public async Task Pb20_CustomerOverview360_Returns404ForUnknown_AndExactEightMetricsAcrossRoles()
    {
        using var sales = fixture.CreateSalesClient();
        using var ops = await fixture.CreateAuthenticatedClientAsync("binh.tran", "Ops@123");

        var notFound = await sales.GetAsync($"/api/customers/{Guid.NewGuid()}/overview");
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var createCust = await sales.PostAsJsonAsync("/api/customers", new CreateCustomerRequest
        {
            CustomerCode = $"KH-T88-{suffix}",
            CompanyName = $"Công ty TNHH Cảng Biển 360 {suffix}",
            TaxCode = $"0318{Random.Shared.Next(100000, 999999)}",
            LegalRepresentative = "Nguyễn Thành Công",
            ContactPerson = "Phạm Thu Hà",
            ContactEmail = $"ha.{suffix.ToLowerInvariant()}@cang360.vn",
            ContactPhone = "0908654321",
            Address = "456 Nguyễn Thị Định, TP. Thủ Đức, TP.HCM"
        });
        Assert.Equal(HttpStatusCode.Created, createCust.StatusCode);
        var customer = (await createCust.Content.ReadFromJsonAsync<CustomerResponse>(TestData.Json))!;

        var todayVn = fixture.Services.GetRequiredService<IDateTimeProvider>().TodayVietnam;
        var nowUtc = DateTime.UtcNow;
        var seq = Random.Shared.Next(710, 780);
        var activeContractId = Guid.NewGuid();
        var activeContractFarId = Guid.NewGuid();
        var draftContractId = Guid.NewGuid();
        var plEff1Id = Guid.NewGuid();
        var plEff2Id = Guid.NewGuid();
        var plDraftId = Guid.NewGuid();

        try
        {
            await using (var db = fixture.CreateDbContext())
            {
                db.Contracts.AddRange(
                    new Contract
                    {
                        Id = activeContractId,
                        ContractCode = $"HD-2026-{seq}",
                        ContractName = "HĐ hiệu lực sắp hết hạn trong 10 ngày",
                        CustomerId = customer.Id,
                        EffectiveFrom = todayVn.AddMonths(-5),
                        EffectiveTo = todayVn.AddDays(10),
                        ContractValue = 320_000_000m,
                        Currency = "VND",
                        PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                        ServiceTerms = "Khai thác container 20ft và 40ft tại cảng.",
                        Status = ContractStatusConstants.Active,
                        CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                        CreatedAt = nowUtc
                    },
                    new Contract
                    {
                        Id = activeContractFarId,
                        ContractCode = $"HD-2026-{seq + 1}",
                        ContractName = "HĐ hiệu lực còn dài hạn",
                        CustomerId = customer.Id,
                        EffectiveFrom = todayVn.AddMonths(-1),
                        EffectiveTo = todayVn.AddDays(180),
                        ContractValue = 180_000_000m,
                        Currency = "VND",
                        PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                        ServiceTerms = "Lưu kho lạnh và bốc xếp hàng hóa.",
                        Status = ContractStatusConstants.Active,
                        CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                        CreatedAt = nowUtc
                    },
                    new Contract
                    {
                        Id = draftContractId,
                        ContractCode = $"HD-2026-{seq + 2}",
                        ContractName = "HĐ nháp không cộng vào giá trị hiệu lực",
                        CustomerId = customer.Id,
                        EffectiveFrom = todayVn,
                        EffectiveTo = todayVn.AddYears(1),
                        ContractValue = 95_000_000m,
                        Currency = "VND",
                        PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                        ServiceTerms = "Vận chuyển hàng hóa đường bộ nội địa.",
                        Status = ContractStatusConstants.Draft,
                        CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                        CreatedAt = nowUtc
                    });

                db.PriceLists.AddRange(
                    new PriceList
                    {
                        Id = plEff1Id,
                        PriceListCode = $"BG-2026-{seq}",
                        Name = "Bảng giá container hiệu lực",
                        ScopeType = PriceListScopeTypes.Customer,
                        CustomerId = customer.Id,
                        ServiceCategory = ServiceCategories.ContainerOps,
                        VersionNumber = 1,
                        RootPriceListId = plEff1Id,
                        ValidFrom = todayVn.AddDays(-20),
                        ValidTo = todayVn.AddDays(60),
                        Currency = "VND",
                        Status = PriceListStatusConstants.Effective,
                        EffectiveAt = nowUtc,
                        CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                        CreatedAt = nowUtc
                    },
                    new PriceList
                    {
                        Id = plEff2Id,
                        PriceListCode = $"BG-2026-{seq + 1}",
                        Name = "Bảng giá lưu kho hiệu lực",
                        ScopeType = PriceListScopeTypes.Contract,
                        CustomerId = customer.Id,
                        ContractId = activeContractId,
                        ServiceCategory = ServiceCategories.Warehousing,
                        VersionNumber = 1,
                        RootPriceListId = plEff2Id,
                        ValidFrom = todayVn.AddDays(-20),
                        ValidTo = todayVn.AddDays(10),
                        Currency = "VND",
                        Status = PriceListStatusConstants.Effective,
                        EffectiveAt = nowUtc,
                        CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                        CreatedAt = nowUtc
                    },
                    new PriceList
                    {
                        Id = plDraftId,
                        PriceListCode = $"BG-2026-{seq + 2}",
                        Name = "Bảng giá vận chuyển nháp",
                        ScopeType = PriceListScopeTypes.Customer,
                        CustomerId = customer.Id,
                        ServiceCategory = ServiceCategories.Transport,
                        VersionNumber = 1,
                        RootPriceListId = plDraftId,
                        ValidFrom = todayVn,
                        ValidTo = todayVn.AddDays(90),
                        Currency = "VND",
                        Status = PriceListStatusConstants.Draft,
                        CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                        CreatedAt = nowUtc
                    });

                db.ActualVolumeRecords.AddRange(
                    new ActualVolumeRecord
                    {
                        Id = Guid.NewGuid(),
                        VolumeCode = $"SL-2026-{seq}",
                        CustomerId = customer.Id,
                        ContractId = activeContractId,
                        BillingPeriod = "2026-09",
                        PeriodFrom = new DateOnly(2026, 9, 1),
                        PeriodTo = new DateOnly(2026, 9, 30),
                        Status = ActualVolumeStatusConstants.Locked,
                        LockedBy = "NV-KT-001 | Trần Minh Bình",
                        LockedAt = nowUtc,
                        CreatedBy = "NV-KT-001 | Trần Minh Bình",
                        CreatedAt = nowUtc
                    },
                    new ActualVolumeRecord
                    {
                        Id = Guid.NewGuid(),
                        VolumeCode = $"SL-2026-{seq + 1}",
                        CustomerId = customer.Id,
                        ContractId = activeContractId,
                        BillingPeriod = "2026-10",
                        PeriodFrom = new DateOnly(2026, 10, 1),
                        PeriodTo = new DateOnly(2026, 10, 31),
                        Status = ActualVolumeStatusConstants.Reconciled,
                        ReconciledBy = "NV-KT-001 | Trần Minh Bình",
                        ReconciledAt = nowUtc,
                        CreatedBy = "NV-KT-001 | Trần Minh Bình",
                        CreatedAt = nowUtc
                    });

                await db.SaveChangesAsync();
            }

            foreach (var client in new[] { sales, ops })
            {
                var overview = (await client.GetFromJsonAsync<CustomerOverviewResponse>(
                    $"/api/customers/{customer.Id}/overview",
                    TestData.Json))!;

                Assert.Equal(customer.Id, overview.Customer.Id);
                Assert.Equal(3, overview.Metrics.TotalContracts);
                Assert.Equal(2, overview.Metrics.ActiveContracts);
                Assert.Equal(1, overview.Metrics.ExpiringSoonContracts);
                Assert.Equal(500_000_000m, overview.Metrics.TotalActiveContractValue);
                Assert.Equal(3, overview.Metrics.TotalPriceLists);
                Assert.Equal(2, overview.Metrics.EffectivePriceLists);
                Assert.Equal(2, overview.Metrics.TotalActualVolumeRecords);
                Assert.Equal(1, overview.Metrics.LockedVolumeRecords);
            }
        }
        finally
        {
            await using var dbClean = fixture.CreateDbContext();
            await dbClean.ActualVolumeRecords.Where(v => v.CustomerId == customer.Id).ExecuteDeleteAsync();
            await dbClean.PriceLists.Where(p => p.CustomerId == customer.Id).ExecuteDeleteAsync();
            await dbClean.Contracts.Where(c => c.CustomerId == customer.Id).ExecuteDeleteAsync();
            await dbClean.Customers.Where(c => c.Id == customer.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Pb18_SuggestedServices_EnforcesContractOverCustomerPrecedence_AsOfDate_AndCatalogFallback()
    {
        using var sales = fixture.CreateSalesClient();
        using var ops = await fixture.CreateAuthenticatedClientAsync("binh.tran", "Ops@123");

        var notFound = await ops.GetAsync($"/api/actual-volumes/contracts/{Guid.NewGuid()}/suggested-services");
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);

        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var createCust = await sales.PostAsJsonAsync("/api/customers", new CreateCustomerRequest
        {
            CustomerCode = $"KH-SG-{suffix}",
            CompanyName = $"Công ty TNHH Tiếp vận Gợi ý {suffix}",
            TaxCode = $"0317{Random.Shared.Next(100000, 999999)}",
            LegalRepresentative = "Lê Minh Hoàng",
            ContactPerson = "Vũ Ngọc Lan",
            ContactEmail = $"lan.{suffix.ToLowerInvariant()}@tiepvan.vn",
            ContactPhone = "0912345678",
            Address = "789 Võ Văn Kiệt, TP.HCM"
        });
        Assert.Equal(HttpStatusCode.Created, createCust.StatusCode);
        var customer = (await createCust.Content.ReadFromJsonAsync<CustomerResponse>(TestData.Json))!;

        var todayVn = fixture.Services.GetRequiredService<IDateTimeProvider>().TodayVietnam;
        var nowUtc = DateTime.UtcNow;
        var seq = Random.Shared.Next(790, 860);
        var contractId = Guid.NewGuid();
        var customerPlId = Guid.NewGuid();
        var contractPlId = Guid.NewGuid();

        try
        {
            await using (var db = fixture.CreateDbContext())
            {
                db.Contracts.Add(new Contract
                {
                    Id = contractId,
                    ContractCode = $"HD-2026-{seq}",
                    ContractName = "HĐ kiểm thử ưu tiên đơn giá Contract > Customer",
                    CustomerId = customer.Id,
                    EffectiveFrom = todayVn.AddMonths(-2),
                    EffectiveTo = todayVn.AddMonths(6),
                    ContractValue = 400_000_000m,
                    Currency = "VND",
                    PaymentTerms = "Thanh toán chuyển khoản trong vòng 30 ngày.",
                    ServiceTerms = "Khai thác container và bốc xếp hàng hóa tại cảng.",
                    Status = ContractStatusConstants.Active,
                    CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                    CreatedAt = nowUtc
                });
                await db.SaveChangesAsync();
            }

            // 1. Chưa có bảng giá hiệu lực -> fallback về 12 dịch vụ danh mục chuẩn (UnitPrice = null)
            var fallback = (await ops.GetFromJsonAsync<ContractSuggestedServicesResponse>(
                $"/api/actual-volumes/contracts/{contractId}/suggested-services?asOfDate={todayVn:yyyy-MM-dd}",
                TestData.Json))!;
            Assert.False(fallback.HasEffectivePriceList);
            Assert.Equal(ServiceCatalogDefaults.Items.Count, fallback.Items.Count);
            Assert.All(fallback.Items, i =>
            {
                Assert.Equal("Catalog", i.Source);
                Assert.Null(i.UnitPrice);
            });

            // 2. Nạp bảng giá chung Khách hàng (hiệu lực +/-30 ngày) và bảng giá riêng Hợp đồng (hiệu lực +/-15 ngày)
            await using (var db = fixture.CreateDbContext())
            {
                db.PriceLists.AddRange(
                    new PriceList
                    {
                        Id = customerPlId,
                        PriceListCode = $"BG-2026-{seq}",
                        Name = "Bảng giá chung khách hàng",
                        ScopeType = PriceListScopeTypes.Customer,
                        CustomerId = customer.Id,
                        ServiceCategory = ServiceCategories.ContainerOps,
                        VersionNumber = 1,
                        RootPriceListId = customerPlId,
                        ValidFrom = todayVn.AddDays(-30),
                        ValidTo = todayVn.AddDays(30),
                        Currency = "VND",
                        Status = PriceListStatusConstants.Effective,
                        EffectiveAt = nowUtc,
                        CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                        CreatedAt = nowUtc,
                        Items =
                        [
                            new PriceListItem { Id = Guid.NewGuid(), ServiceCode = "DV-CONT-20", ServiceName = "Container 20ft (Giá KH)", UnitOfMeasure = UnitOfMeasures.Container, UnitPrice = 1_100_000m, VatRate = 8m, SortOrder = 1, CreatedAt = nowUtc },
                            new PriceListItem { Id = Guid.NewGuid(), ServiceCode = "DV-CONT-40", ServiceName = "Container 40ft (Giá KH)", UnitOfMeasure = UnitOfMeasures.Container, UnitPrice = 1_900_000m, VatRate = 8m, SortOrder = 2, CreatedAt = nowUtc }
                        ]
                    },
                    new PriceList
                    {
                        Id = contractPlId,
                        PriceListCode = $"BG-2026-{seq + 1}",
                        Name = "Bảng giá ưu đãi riêng hợp đồng",
                        ScopeType = PriceListScopeTypes.Contract,
                        CustomerId = customer.Id,
                        ContractId = contractId,
                        ServiceCategory = ServiceCategories.ContainerOps,
                        VersionNumber = 1,
                        RootPriceListId = contractPlId,
                        ValidFrom = todayVn.AddDays(-15),
                        ValidTo = todayVn.AddDays(15),
                        Currency = "VND",
                        Status = PriceListStatusConstants.Effective,
                        EffectiveAt = nowUtc,
                        CreatedBy = "NV-KD-001 | Nguyễn Văn An",
                        CreatedAt = nowUtc,
                        Items =
                        [
                            new PriceListItem { Id = Guid.NewGuid(), ServiceCode = "DV-CONT-20", ServiceName = "Container 20ft (Ưu đãi HĐ)", UnitOfMeasure = UnitOfMeasures.Container, UnitPrice = 960_000m, VatRate = 8m, SortOrder = 1, CreatedAt = nowUtc }
                        ]
                    });
                await db.SaveChangesAsync();
            }

            // Tại todayVn: DV-CONT-20 lấy ưu đãi Hợp đồng (960k), DV-CONT-40 lấy Khách hàng (1.9M)
            var onToday = (await ops.GetFromJsonAsync<ContractSuggestedServicesResponse>(
                $"/api/actual-volumes/contracts/{contractId}/suggested-services?asOfDate={todayVn:yyyy-MM-dd}",
                TestData.Json))!;
            Assert.True(onToday.HasEffectivePriceList);
            Assert.Equal(2, onToday.Items.Count);

            var cont20Today = Assert.Single(onToday.Items, i => i.ServiceCode == "DV-CONT-20");
            Assert.Equal(PriceListScopeTypes.Contract, cont20Today.Source);
            Assert.Equal(960_000m, cont20Today.UnitPrice);
            Assert.Equal(contractPlId, cont20Today.PriceListId);
            Assert.NotNull(cont20Today.PriceListItemId);

            var cont40Today = Assert.Single(onToday.Items, i => i.ServiceCode == "DV-CONT-40");
            Assert.Equal(PriceListScopeTypes.Customer, cont40Today.Source);
            Assert.Equal(1_900_000m, cont40Today.UnitPrice);
            Assert.Equal(customerPlId, cont40Today.PriceListId);

            // Tại todayVn + 20 ngày: bảng giá riêng HĐ đã qua validTo (+15d), tự động quay về bảng giá Khách hàng (1.1M)
            var onPlus20 = (await ops.GetFromJsonAsync<ContractSuggestedServicesResponse>(
                $"/api/actual-volumes/contracts/{contractId}/suggested-services?asOfDate={todayVn.AddDays(20):yyyy-MM-dd}",
                TestData.Json))!;
            Assert.True(onPlus20.HasEffectivePriceList);
            var cont20Plus20 = Assert.Single(onPlus20.Items, i => i.ServiceCode == "DV-CONT-20");
            Assert.Equal(PriceListScopeTypes.Customer, cont20Plus20.Source);
            Assert.Equal(1_100_000m, cont20Plus20.UnitPrice);

            // Tại todayVn + 60 ngày: vượt ngoài cả 2 bảng giá -> tự fallback về danh mục chuẩn
            var onPlus60 = (await ops.GetFromJsonAsync<ContractSuggestedServicesResponse>(
                $"/api/actual-volumes/contracts/{contractId}/suggested-services?asOfDate={todayVn.AddDays(60):yyyy-MM-dd}",
                TestData.Json))!;
            Assert.False(onPlus60.HasEffectivePriceList);
            Assert.Equal(ServiceCatalogDefaults.Items.Count, onPlus60.Items.Count);
        }
        finally
        {
            await using var dbClean = fixture.CreateDbContext();
            await dbClean.PriceLists.Where(p => p.CustomerId == customer.Id).ExecuteDeleteAsync();
            await dbClean.Contracts.Where(c => c.CustomerId == customer.Id).ExecuteDeleteAsync();
            await dbClean.Customers.Where(c => c.Id == customer.Id).ExecuteDeleteAsync();
        }
    }
}
