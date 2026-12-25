using AbcBusinessManagement.Application.DTOs.ActualVolumes;
using AbcBusinessManagement.Application.DTOs.Customers;
using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.UnitTests;

public sealed class Sprint05DtosAndCatalogUnitTests
{
    public static IEnumerable<object[]> StandardServiceTemplates() =>
        ServiceCatalogDefaults.Items.Select(item => new object[]
        {
            item.ServiceCode,
            item.ServiceName,
            item.ServiceCategory,
            item.UnitOfMeasure,
            item.DefaultVatRate
        });

    [Theory]
    [MemberData(nameof(StandardServiceTemplates))]
    public void ServiceCatalogDefaults_EveryStandardService_HasValidCategoryUnitAndVat(
        string serviceCode,
        string serviceName,
        string serviceCategory,
        string unitOfMeasure,
        decimal defaultVatRate)
    {
        Assert.False(string.IsNullOrWhiteSpace(serviceCode));
        Assert.False(string.IsNullOrWhiteSpace(serviceName));
        Assert.True(ServiceCategories.IsValid(serviceCategory));
        Assert.True(UnitOfMeasures.IsValid(unitOfMeasure));
        Assert.InRange(defaultVatRate, 0m, 100m);
    }

    [Fact]
    public void ServiceCatalogDefaults_HasUniqueServiceCodesAndCoversAllFourCategories()
    {
        var codes = ServiceCatalogDefaults.Items
            .Select(x => x.ServiceCode.Trim().ToUpperInvariant())
            .ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());

        var categories = ServiceCatalogDefaults.Items
            .Select(x => x.ServiceCategory)
            .Distinct()
            .ToHashSet(StringComparer.Ordinal);
        foreach (var cat in ServiceCategories.All)
        {
            Assert.Contains(cat, categories);
        }
    }

    [Fact]
    public void DocumentLifecycleRunResult_ComputedCounts_MatchCodeCollectionsExactly()
    {
        var result = new DocumentLifecycleRunResult
        {
            EvaluatedDate = new DateOnly(2026, 12, 25),
            LockAcquired = true,
            ActivatedContractCodes = ["HD-2026-001", "HD-2026-002"],
            ExpiredContractCodes = ["HD-2025-099"],
            ActivatedPriceListCodes = ["BG-2026-005"],
            SupersededPriceListCodes = ["BG-2026-001", "BG-2026-002"],
            ExpiredPriceListCodes = ["BG-2025-010", "BG-2025-011", "BG-2025-012"],
            ExpiringContractAlertCount = 4,
            ExpiringPriceListAlertCount = 2,
            ExecutedAtUtc = new DateTime(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc)
        };

        Assert.Equal(2, result.ActivatedContractCount);
        Assert.Equal(1, result.ExpiredContractCount);
        Assert.Equal(1, result.ActivatedPriceListCount);
        Assert.Equal(2, result.SupersededPriceListCount);
        Assert.Equal(3, result.ExpiredPriceListCount);
        Assert.Equal(4, result.ExpiringContractAlertCount);
        Assert.Equal(2, result.ExpiringPriceListAlertCount);
    }

    [Fact]
    public void DocumentLifecycleRunResult_DefaultInstance_HasZeroCountsAndEmptyLists()
    {
        var empty = new DocumentLifecycleRunResult();
        Assert.False(empty.LockAcquired);
        Assert.Equal(0, empty.ActivatedContractCount);
        Assert.Equal(0, empty.ExpiredContractCount);
        Assert.Equal(0, empty.ActivatedPriceListCount);
        Assert.Equal(0, empty.SupersededPriceListCount);
        Assert.Equal(0, empty.ExpiredPriceListCount);
        Assert.Empty(empty.ActivatedContractCodes);
        Assert.Empty(empty.ExpiredPriceListCodes);
    }

    [Fact]
    public void OutboxEventTypes_AllSupported_IncludesAllTwelveWorkflowLifecycleAndSprint05Events()
    {
        Assert.Equal(12, OutboxEventTypes.AllSupported.Count);
        Assert.Equal(5, OutboxEventTypes.Sprint05EventTypes.Count);
        foreach (var ev in OutboxEventTypes.Sprint05EventTypes)
        {
            Assert.Contains(ev, OutboxEventTypes.AllSupported);
        }
    }

    [Fact]
    public void CustomerOverviewAndSuggestedServicesDtos_InitializeWithSafeNonNullDefaults()
    {
        var overview = new CustomerOverviewResponse();
        Assert.NotNull(overview.Customer);
        Assert.NotNull(overview.Metrics);
        Assert.Equal(0m, overview.Metrics.TotalActiveContractValue);

        var suggested = new ContractSuggestedServicesResponse();
        Assert.NotNull(suggested.Items);
        Assert.Empty(suggested.Items);
        Assert.False(suggested.HasEffectivePriceList);

        var payload = new DocumentExpiringSoonOutboxPayload();
        Assert.Equal(string.Empty, payload.DocumentTypeCode);
    }
}
