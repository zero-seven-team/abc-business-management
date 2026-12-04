using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.Contracts;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.UnitTests;

public sealed class ContractUpdateValidationTests
{
    private static readonly Guid ActiveCustomerId = Guid.Parse("11111111-1111-1111-1111-111111111101");

    [Fact]
    public void ValidateUpdate_ValidRequest_TrimsAndPasses()
    {
        var req = new UpdateContractRequest
        {
            ContractName = "  Hợp đồng cập nhật dịch vụ kho bãi 2026  ",
            CustomerId = ActiveCustomerId,
            EffectiveFrom = new DateOnly(2026, 11, 1),
            EffectiveTo = new DateOnly(2027, 11, 1),
            ContractValue = 250_000_000m,
            Currency = "VND",
            PaymentTerms = "  Thanh toán chuyển khoản trong 30 ngày kể từ ngày xuất hóa đơn.  ",
            ServiceTerms = "  Lưu kho container lạnh và xếp dỡ theo phụ lục đính kèm.  ",
            Note = "Điều chỉnh giá trị"
        };

        CreateContractValidator.Validate(req, out var name, out var paymentTerms, out var serviceTerms);

        Assert.Equal("Hợp đồng cập nhật dịch vụ kho bãi 2026", name);
        Assert.Equal("Thanh toán chuyển khoản trong 30 ngày kể từ ngày xuất hóa đơn.", paymentTerms);
        Assert.Equal("Lưu kho container lạnh và xếp dỡ theo phụ lục đính kèm.", serviceTerms);
    }

    [Fact]
    public void ValidateUpdate_NullRequest_IsRejected()
    {
        var ex = Assert.Throws<RequestValidationException>(() =>
            CreateContractValidator.Validate((UpdateContractRequest?)null, out _, out _, out _));

        Assert.Contains("request", ex.Errors.Keys);
    }

    [Fact]
    public void ValidateUpdate_InvalidDatesAndValue_IsRejected()
    {
        var req = new UpdateContractRequest
        {
            ContractName = "HĐ",
            CustomerId = Guid.Empty,
            EffectiveFrom = new DateOnly(2027, 5, 1),
            EffectiveTo = new DateOnly(2026, 5, 1),
            ContractValue = -500m,
            Currency = "USD",
            PaymentTerms = "Ngắn",
            ServiceTerms = "Ngắn"
        };

        var ex = Assert.Throws<RequestValidationException>(() =>
            CreateContractValidator.Validate(req, out _, out _, out _));

        foreach (var field in new[]
                 {
                     "contractName",
                     "customerId",
                     "effectiveTo",
                     "contractValue",
                     "currency",
                     "paymentTerms",
                     "serviceTerms"
                 })
        {
            Assert.Contains(field, ex.Errors.Keys);
        }
    }

    [Theory]
    [InlineData(ContractStatusConstants.Draft, true)]
    [InlineData(ContractStatusConstants.RevisionRequested, true)]
    [InlineData(ContractStatusConstants.Submitted, false)]
    [InlineData(ContractStatusConstants.UnderReview, false)]
    [InlineData(ContractStatusConstants.Approved, false)]
    [InlineData(ContractStatusConstants.Active, false)]
    [InlineData(ContractStatusConstants.Rejected, false)]
    [InlineData(ContractStatusConstants.Expired, false)]
    [InlineData(ContractStatusConstants.Cancelled, false)]
    public void ContractStatus_IsEditable_EnforcesCtr01Rule(string status, bool expectedEditable)
    {
        Assert.Equal(expectedEditable, ContractStatusConstants.IsEditable(status));
    }
}
