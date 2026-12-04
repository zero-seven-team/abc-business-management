using System.Text.RegularExpressions;
using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.DTOs.Customers;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.Application.Customers;

public sealed record ValidatedCustomerFields(
    string CustomerCode,
    string CompanyName,
    string TaxCode,
    string LegalRepresentative,
    string ContactPerson,
    string ContactEmail,
    string ContactPhone,
    string Address);

public static partial class CustomerValidator
{
    public const string InactiveCustomerStatus = "Inactive";

    [GeneratedRegex(@"^[A-Z0-9-]{3,50}$", RegexOptions.CultureInvariant)]
    private static partial Regex CustomerCodeRegex();

    [GeneratedRegex(@"^[0-9-]{10,14}$", RegexOptions.CultureInvariant)]
    private static partial Regex TaxCodeRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^[0-9+\-\s().]{8,20}$", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneRegex();

    public static ValidatedCustomerFields Validate(CreateCustomerRequest? request)
    {
        if (request is null)
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["request"] = ["Dữ liệu khách hàng không được để trống."]
            });
        }

        return ValidateCore(
            request.CustomerCode,
            request.CompanyName,
            request.TaxCode,
            request.LegalRepresentative,
            request.ContactPerson,
            request.ContactEmail,
            request.ContactPhone,
            request.Address);
    }

    public static ValidatedCustomerFields Validate(UpdateCustomerRequest? request)
    {
        if (request is null)
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["request"] = ["Dữ liệu cập nhật khách hàng không được để trống."]
            });
        }

        return ValidateCore(
            request.CustomerCode,
            request.CompanyName,
            request.TaxCode,
            request.LegalRepresentative,
            request.ContactPerson,
            request.ContactEmail,
            request.ContactPhone,
            request.Address);
    }

    public static string ValidateStatus(UpdateCustomerStatusRequest? request)
    {
        var raw = request?.Status?.Trim() ?? string.Empty;
        if (string.Equals(raw, AuditConstants.ActiveCustomerStatus, StringComparison.OrdinalIgnoreCase))
        {
            return AuditConstants.ActiveCustomerStatus;
        }

        if (string.Equals(raw, InactiveCustomerStatus, StringComparison.OrdinalIgnoreCase))
        {
            return InactiveCustomerStatus;
        }

        throw new RequestValidationException(new Dictionary<string, string[]>
        {
            ["status"] = ["Trạng thái khách hàng chỉ chấp nhận 'Active' hoặc 'Inactive'."]
        });
    }

    private static ValidatedCustomerFields ValidateCore(
        string? rawCode,
        string? rawCompanyName,
        string? rawTaxCode,
        string? rawLegalRep,
        string? rawContactPerson,
        string? rawEmail,
        string? rawPhone,
        string? rawAddress)
    {
        var errors = new Dictionary<string, string[]>();

        var customerCode = rawCode?.Trim().ToUpperInvariant() ?? string.Empty;
        var companyName = rawCompanyName?.Trim() ?? string.Empty;
        var taxCode = rawTaxCode?.Trim() ?? string.Empty;
        var legalRep = rawLegalRep?.Trim() ?? string.Empty;
        var contactPerson = rawContactPerson?.Trim() ?? string.Empty;
        var contactEmail = rawEmail?.Trim().ToLowerInvariant() ?? string.Empty;
        var contactPhone = rawPhone?.Trim() ?? string.Empty;
        var address = rawAddress?.Trim() ?? string.Empty;

        if (!CustomerCodeRegex().IsMatch(customerCode))
        {
            errors["customerCode"] = ["Mã khách hàng phải gồm 3-50 ký tự chữ in hoa, chữ số hoặc dấu gạch ngang (ví dụ: KH-ABC-010)."];
        }

        if (companyName.Length is < 3 or > 255)
        {
            errors["companyName"] = ["Tên doanh nghiệp phải có độ dài từ 3 đến 255 ký tự."];
        }

        if (!TaxCodeRegex().IsMatch(taxCode))
        {
            errors["taxCode"] = ["Mã số thuế phải gồm 10-14 chữ số (có thể kèm dấu gạch ngang)."];
        }

        if (legalRep.Length is < 2 or > 150)
        {
            errors["legalRepresentative"] = ["Tên người đại diện pháp luật phải có độ dài từ 2 đến 150 ký tự."];
        }

        if (contactPerson.Length is < 2 or > 150)
        {
            errors["contactPerson"] = ["Tên người liên hệ phải có độ dài từ 2 đến 150 ký tự."];
        }

        if (contactEmail.Length > 150 || !EmailRegex().IsMatch(contactEmail))
        {
            errors["contactEmail"] = ["Địa chỉ email liên hệ không hợp lệ."];
        }

        if (!PhoneRegex().IsMatch(contactPhone))
        {
            errors["contactPhone"] = ["Số điện thoại liên hệ không hợp lệ (8-20 ký tự số)."];
        }

        if (address.Length is < 5 or > 500)
        {
            errors["address"] = ["Địa chỉ trụ sở phải có độ dài từ 5 đến 500 ký tự."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }

        return new ValidatedCustomerFields(
            customerCode,
            companyName,
            taxCode,
            legalRep,
            contactPerson,
            contactEmail,
            contactPhone,
            address);
    }
}
