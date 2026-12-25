using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.DTOs.PriceLists;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.Application.PriceLists;

public static class PriceListValidator
{
    public static void ValidateCreateOrUpdate(
        string? name,
        string? scopeType,
        Guid customerId,
        Guid? contractId,
        string? serviceCategory,
        DateOnly validFrom,
        DateOnly validTo,
        string? notes,
        IReadOnlyList<PriceListItemInput>? items,
        out string trimmedName,
        out string normalizedScopeType,
        out string normalizedCategory,
        out string? trimmedNotes,
        out List<NormalizedPriceListItem> normalizedItems)
    {
        var errors = new Dictionary<string, string[]>();

        trimmedName = name?.Trim() ?? string.Empty;
        trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        normalizedScopeType = string.Empty;
        normalizedCategory = string.Empty;
        normalizedItems = [];

        if (trimmedName.Length is < 3 or > 250)
        {
            errors["name"] = ["Tên bảng giá là bắt buộc và phải có độ dài từ 3 đến 250 ký tự."];
        }

        if (!PriceListScopeTypes.IsValid(scopeType))
        {
            errors["scopeType"] = ["Phạm vi áp dụng phải là Theo hợp đồng (Contract) hoặc Theo khách hàng (Customer)."];
        }
        else
        {
            normalizedScopeType = PriceListScopeTypes.Normalize(scopeType!);
        }

        if (customerId == Guid.Empty)
        {
            errors["customerId"] = ["Vui lòng chọn khách hàng áp dụng bảng giá."];
        }

        if (!ServiceCategories.IsValid(serviceCategory))
        {
            errors["serviceCategory"] = ["Nhóm dịch vụ không hợp lệ."];
        }
        else
        {
            normalizedCategory = ServiceCategories.Normalize(serviceCategory!);
        }

        if (validFrom == default)
        {
            errors["validFrom"] = ["Ngày bắt đầu hiệu lực là bắt buộc."];
        }

        if (validTo == default)
        {
            errors["validTo"] = ["Ngày kết thúc hiệu lực là bắt buộc."];
        }
        else if (validFrom != default && validTo < validFrom)
        {
            errors["validTo"] = ["Ngày kết thúc hiệu lực phải lớn hơn hoặc bằng ngày bắt đầu hiệu lực."];
        }

        if (trimmedNotes is not null && trimmedNotes.Length > 1000)
        {
            errors["notes"] = ["Ghi chú bảng giá không được vượt quá 1000 ký tự."];
        }

        if (items is null || items.Count == 0)
        {
            errors["items"] = ["Bảng giá phải có ít nhất 1 hạng mục đơn giá dịch vụ."];
        }
        else if (items.Count > 100)
        {
            errors["items"] = ["Mỗi bảng giá không được vượt quá 100 hạng mục dịch vụ."];
        }
        else
        {
            var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var duplicateCode = (string?)null;

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var code = item.ServiceCode?.Trim().ToUpperInvariant() ?? string.Empty;
                var serviceName = item.ServiceName?.Trim() ?? string.Empty;
                var description = string.IsNullOrWhiteSpace(item.Description) ? null : item.Description.Trim();

                if (code.Length is < 2 or > 50)
                {
                    errors[$"items[{i}].serviceCode"] = [$"Mã dịch vụ tại dòng {i + 1} phải dài từ 2 đến 50 ký tự."];
                }
                else if (!seenCodes.Add(code))
                {
                    duplicateCode ??= code;
                }

                if (serviceName.Length is < 2 or > 250)
                {
                    errors[$"items[{i}].serviceName"] = [$"Tên dịch vụ tại dòng {i + 1} phải dài từ 2 đến 250 ký tự."];
                }

                var normalizedUnit = string.Empty;
                if (!UnitOfMeasures.IsValid(item.UnitOfMeasure))
                {
                    errors[$"items[{i}].unitOfMeasure"] = [$"Đơn vị tính tại dòng {i + 1} không hợp lệ."];
                }
                else
                {
                    normalizedUnit = UnitOfMeasures.Normalize(item.UnitOfMeasure);
                }

                if (item.UnitPrice <= 0
                    || item.UnitPrice > 999_999_999_999.99m
                    || decimal.Round(item.UnitPrice, 2) != item.UnitPrice)
                {
                    errors[$"items[{i}].unitPrice"] = [$"Đơn giá tại dòng {i + 1} phải lớn hơn 0 và tối đa 2 chữ số thập phân."];
                }

                if (item.VatRate < 0 || item.VatRate > 100 || decimal.Round(item.VatRate, 2) != item.VatRate)
                {
                    errors[$"items[{i}].vatRate"] = [$"Thuế suất VAT tại dòng {i + 1} phải nằm trong khoảng 0 đến 100%."];
                }

                if (description is not null && description.Length > 500)
                {
                    errors[$"items[{i}].description"] = [$"Diễn giải tại dòng {i + 1} không được vượt quá 500 ký tự."];
                }

                if (errors.Count == 0 && duplicateCode is null)
                {
                    normalizedItems.Add(new NormalizedPriceListItem(
                        code,
                        serviceName,
                        normalizedUnit,
                        item.UnitPrice,
                        item.VatRate,
                        description,
                        i + 1));
                }
            }

            if (errors.Count > 0)
            {
                throw new RequestValidationException(errors);
            }

            if (duplicateCode is not null)
            {
                throw new DomainException(
                    "PRICE_LIST_DUPLICATE_SERVICE_CODE",
                    $"Mã dịch vụ '{duplicateCode}' bị trùng lặp trong cùng một bảng giá.");
            }
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }

        // Kiểm tra tính nhất quán cơ bản của ScopeType vs ContractId (PRC-01)
        if (string.Equals(normalizedScopeType, PriceListScopeTypes.Contract, StringComparison.Ordinal)
            && (!contractId.HasValue || contractId.Value == Guid.Empty))
        {
            throw new DomainException(
                "PRICE_LIST_SCOPE_INVALID",
                "Bảng giá áp dụng theo Hợp đồng bắt buộc phải chọn hợp đồng tương ứng.");
        }

        if (string.Equals(normalizedScopeType, PriceListScopeTypes.Customer, StringComparison.Ordinal)
            && contractId.HasValue)
        {
            throw new DomainException(
                "PRICE_LIST_SCOPE_INVALID",
                "Bảng giá áp dụng chung theo Khách hàng không được gắn mã hợp đồng cụ thể.");
        }
    }
}

public sealed record NormalizedPriceListItem(
    string ServiceCode,
    string ServiceName,
    string UnitOfMeasure,
    decimal UnitPrice,
    decimal VatRate,
    string? Description,
    int SortOrder);
