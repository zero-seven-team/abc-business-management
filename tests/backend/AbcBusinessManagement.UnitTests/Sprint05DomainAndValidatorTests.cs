using AbcBusinessManagement.Application.ActualVolumes;
using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.DTOs.ActualVolumes;
using AbcBusinessManagement.Application.DTOs.PriceLists;
using AbcBusinessManagement.Application.PriceLists;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.UnitTests;

public sealed class Sprint05DomainAndValidatorTests
{
    [Fact]
    public void ServiceCatalogAndStatusConstants_CoverAllSprint05Rules()
    {
        Assert.Equal(4, ServiceCategories.All.Count);
        Assert.Equal(5, UnitOfMeasures.All.Count);
        Assert.True(ServiceCatalogDefaults.Items.Count >= 12);

        // PRC-06: Bảng giá cho phép chỉnh sửa khi Draft, RevisionRequested và Rejected
        Assert.True(PriceListStatusConstants.IsEditable(PriceListStatusConstants.Draft));
        Assert.True(PriceListStatusConstants.IsEditable(PriceListStatusConstants.RevisionRequested));
        Assert.True(PriceListStatusConstants.IsEditable(PriceListStatusConstants.Rejected));
        Assert.False(PriceListStatusConstants.IsEditable(PriceListStatusConstants.Effective));
        Assert.False(PriceListStatusConstants.IsEditable(PriceListStatusConstants.Approved));
        Assert.False(PriceListStatusConstants.IsEditable(PriceListStatusConstants.Superseded));

        Assert.True(PriceListStatusConstants.CanCreateNewVersion(PriceListStatusConstants.Effective));
        Assert.True(PriceListStatusConstants.CanCreateNewVersion(PriceListStatusConstants.Expired));
        Assert.False(PriceListStatusConstants.CanCreateNewVersion(PriceListStatusConstants.Draft));

        Assert.Equal(3, ActualVolumeStatusConstants.All.Count);
        Assert.Equal("SL", ActualVolumeStatusConstants.CodePrefix);
        Assert.Equal("ACTUAL_VOLUME", ActualVolumeStatusConstants.DocumentSequenceTypeCode);
    }

    [Fact]
    public void PriceListValidator_AcceptsValidContractScopePayload()
    {
        var customerId = Guid.NewGuid();
        var contractId = Guid.NewGuid();

        PriceListValidator.ValidateCreateOrUpdate(
            "Bảng giá khai thác container 2026",
            "contract",
            customerId,
            contractId,
            "container_ops",
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            "Áp dụng cảng Cát Lái",
            [
                new PriceListItemInput
                {
                    ServiceCode = "dv-cont-20",
                    ServiceName = "Nâng hạ container 20ft",
                    UnitOfMeasure = "container",
                    UnitPrice = 1_200_000m,
                    VatRate = 8m
                }
            ],
            out var trimmedName,
            out var normalizedScope,
            out var normalizedCategory,
            out var trimmedNotes,
            out var items);

        Assert.Equal("Bảng giá khai thác container 2026", trimmedName);
        Assert.Equal(PriceListScopeTypes.Contract, normalizedScope);
        Assert.Equal(ServiceCategories.ContainerOps, normalizedCategory);
        Assert.Equal("Áp dụng cảng Cát Lái", trimmedNotes);
        var single = Assert.Single(items);
        Assert.Equal("DV-CONT-20", single.ServiceCode);
        Assert.Equal(UnitOfMeasures.Container, single.UnitOfMeasure);
    }

    [Fact]
    public void PriceListValidator_RejectsInvalidDatesDuplicateCodeAndScopeMismatch()
    {
        var item = new PriceListItemInput
        {
            ServiceCode = "DV-CONT-20",
            ServiceName = "Nâng hạ container 20ft",
            UnitOfMeasure = "CONTAINER",
            UnitPrice = 1_000_000m,
            VatRate = 8m
        };

        // PRC-02: validFrom > validTo
        var dateEx = Assert.Throws<RequestValidationException>(() =>
            PriceListValidator.ValidateCreateOrUpdate(
                "Bảng giá lỗi ngày",
                "Customer",
                Guid.NewGuid(),
                null,
                "CONTAINER_OPS",
                new DateOnly(2026, 12, 31),
                new DateOnly(2026, 1, 1),
                null,
                [item],
                out _, out _, out _, out _, out _));
        Assert.Contains("validTo", dateEx.Errors.Keys);

        // Duplicate serviceCode
        var dupEx = Assert.Throws<DomainException>(() =>
            PriceListValidator.ValidateCreateOrUpdate(
                "Bảng giá trùng mã",
                "Customer",
                Guid.NewGuid(),
                null,
                "CONTAINER_OPS",
                new DateOnly(2026, 1, 1),
                new DateOnly(2026, 12, 31),
                null,
                [item, item],
                out _, out _, out _, out _, out _));
        Assert.Equal("PRICE_LIST_DUPLICATE_SERVICE_CODE", dupEx.ErrorCode);

        // PRC-01: Contract scope without contractId
        var scopeEx = Assert.Throws<DomainException>(() =>
            PriceListValidator.ValidateCreateOrUpdate(
                "Bảng giá thiếu hợp đồng",
                "Contract",
                Guid.NewGuid(),
                null,
                "CONTAINER_OPS",
                new DateOnly(2026, 1, 1),
                new DateOnly(2026, 12, 31),
                null,
                [item],
                out _, out _, out _, out _, out _));
        Assert.Equal("PRICE_LIST_SCOPE_INVALID", scopeEx.ErrorCode);

        // PRC-01: Customer scope with contractId
        var custScopeEx = Assert.Throws<DomainException>(() =>
            PriceListValidator.ValidateCreateOrUpdate(
                "Bảng giá khách hàng gắn hợp đồng",
                "Customer",
                Guid.NewGuid(),
                Guid.NewGuid(),
                "CONTAINER_OPS",
                new DateOnly(2026, 1, 1),
                new DateOnly(2026, 12, 31),
                null,
                [item],
                out _, out _, out _, out _, out _));
        Assert.Equal("PRICE_LIST_SCOPE_INVALID", custScopeEx.ErrorCode);
    }

    [Fact]
    public void ActualVolumeValidator_EnforcesPeriodBoundsAndPositiveQuantities()
    {
        var validRequest = new CreateActualVolumeRequest
        {
            ContractId = Guid.NewGuid(),
            BillingPeriod = "2026-12",
            PeriodFrom = new DateOnly(2026, 12, 1),
            PeriodTo = new DateOnly(2026, 12, 31),
            Items =
            [
                new ActualVolumeItemInput
                {
                    ServiceCode = "dv-cont-20",
                    ServiceName = "Nâng hạ container 20ft",
                    ServiceCategory = "CONTAINER_OPS",
                    UnitOfMeasure = "CONTAINER",
                    Quantity = 40m,
                    OperationDate = new DateOnly(2026, 12, 15),
                    ReferenceNo = "VD-001"
                }
            ]
        };

        ActualVolumeValidator.ValidateCreate(
            validRequest,
            out var period,
            out var monthStart,
            out var monthEnd,
            out _,
            out var items);

        Assert.Equal("2026-12", period);
        Assert.Equal(new DateOnly(2026, 12, 1), monthStart);
        Assert.Equal(new DateOnly(2026, 12, 31), monthEnd);
        Assert.Single(items);

        // Out-of-month periodFrom & non-positive quantity & out-of-range operationDate
        var badReq = new CreateActualVolumeRequest
        {
            ContractId = Guid.NewGuid(),
            BillingPeriod = "2026-12",
            PeriodFrom = new DateOnly(2026, 11, 30),
            PeriodTo = new DateOnly(2026, 12, 31),
            Items =
            [
                new ActualVolumeItemInput
                {
                    ServiceCode = "DV-CONT-20",
                    ServiceName = "Nâng hạ container 20ft",
                    ServiceCategory = "CONTAINER_OPS",
                    UnitOfMeasure = "CONTAINER",
                    Quantity = 0m,
                    OperationDate = new DateOnly(2027, 1, 2)
                }
            ]
        };

        var ex = Assert.Throws<RequestValidationException>(() =>
            ActualVolumeValidator.ValidateCreate(badReq, out _, out _, out _, out _, out _));
        Assert.Contains("periodFrom", ex.Errors.Keys);
        Assert.Contains("items[0].quantity", ex.Errors.Keys);
        Assert.Contains("items[0].operationDate", ex.Errors.Keys);
    }
}
