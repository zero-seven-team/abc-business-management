using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.Customers;
using AbcBusinessManagement.Application.DTOs.Customers;

namespace AbcBusinessManagement.UnitTests;

public sealed class CustomerValidationTests
{
    private static CreateCustomerRequest ValidCreateRequest() => new()
    {
        CustomerCode = "  kh-abc-099  ",
        CompanyName = "  Công ty TNHH Thương mại Vận tải Biển Đông  ",
        TaxCode = "0312345678",
        LegalRepresentative = "Ông Trần Quốc Khánh",
        ContactPerson = "Bà Phạm Thu Hà",
        ContactEmail = "  Contact@BienDong.VN ",
        ContactPhone = "0909123456",
        Address = "Số 120 Nguyễn Văn Linh, Quận 7, TP. Hồ Chí Minh"
    };

    [Fact]
    public void ValidateCreate_ValidRequest_NormalizesCustomerCodeAndEmail()
    {
        var validated = CustomerValidator.Validate(ValidCreateRequest());

        Assert.Equal("KH-ABC-099", validated.CustomerCode);
        Assert.Equal("Công ty TNHH Thương mại Vận tải Biển Đông", validated.CompanyName);
        Assert.Equal("contact@biendong.vn", validated.ContactEmail);
        Assert.Equal("Ông Trần Quốc Khánh", validated.LegalRepresentative);
    }

    [Fact]
    public void ValidateCreate_NullRequest_IsRejected()
    {
        var ex = Assert.Throws<RequestValidationException>(() =>
            CustomerValidator.Validate((CreateCustomerRequest?)null));

        Assert.Contains("request", ex.Errors.Keys);
    }

    [Fact]
    public void ValidateCreate_InvalidFields_ReportsAllErrors()
    {
        var req = new CreateCustomerRequest
        {
            CustomerCode = "a@",
            CompanyName = "AB",
            TaxCode = "ABC123",
            LegalRepresentative = "A",
            ContactPerson = "",
            ContactEmail = "invalid-email",
            ContactPhone = "123",
            Address = "HCM"
        };

        var ex = Assert.Throws<RequestValidationException>(() => CustomerValidator.Validate(req));

        foreach (var field in new[]
                 {
                     "customerCode",
                     "companyName",
                     "taxCode",
                     "legalRepresentative",
                     "contactPerson",
                     "contactEmail",
                     "contactPhone",
                     "address"
                 })
        {
            Assert.Contains(field, ex.Errors.Keys);
        }
    }

    [Fact]
    public void ValidateUpdate_ValidRequest_PassesValidation()
    {
        var req = new UpdateCustomerRequest
        {
            CustomerCode = "KH-ABC-100",
            CompanyName = "Công ty CP Logistics Phương Nam",
            TaxCode = "0319876543-001",
            LegalRepresentative = "Ông Lê Minh Tâm",
            ContactPerson = "Bà Nguyễn Mỹ Linh",
            ContactEmail = "linh@phuongnam.vn",
            ContactPhone = "+84 28 3822 1199",
            Address = "45 Lê Duẩn, Quận 1, TP. Hồ Chí Minh",
            Note = "Cập nhật người đại diện"
        };

        var validated = CustomerValidator.Validate(req);
        Assert.Equal("KH-ABC-100", validated.CustomerCode);
        Assert.Equal("0319876543-001", validated.TaxCode);
    }

    [Theory]
    [InlineData("active", "Active")]
    [InlineData("INACTIVE", "Inactive")]
    public void ValidateStatus_ValidValues_ReturnsNormalizedStatus(string raw, string expected)
    {
        var result = CustomerValidator.ValidateStatus(new UpdateCustomerStatusRequest { Status = raw });
        Assert.Equal(expected, result);
    }

    [Fact]
    public void ValidateStatus_InvalidValue_IsRejected()
    {
        var ex = Assert.Throws<RequestValidationException>(() =>
            CustomerValidator.ValidateStatus(new UpdateCustomerStatusRequest { Status = "Locked" }));

        Assert.Equal(["status"], ex.Errors.Keys);
    }
}
