using System.Text.RegularExpressions;
using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.DTOs.ActualVolumes;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.Application.ActualVolumes;

public static partial class ActualVolumeValidator
{
    [GeneratedRegex(@"^([0-9]{4})-(0[1-9]|1[0-2])$")]
    private static partial Regex BillingPeriodRegex();

    public static bool TryParseBillingPeriodBounds(
        string? billingPeriod,
        out string normalizedPeriod,
        out DateOnly monthStart,
        out DateOnly monthEnd)
    {
        normalizedPeriod = billingPeriod?.Trim() ?? string.Empty;
        monthStart = default;
        monthEnd = default;

        var match = BillingPeriodRegex().Match(normalizedPeriod);
        if (!match.Success)
        {
            return false;
        }

        var year = int.Parse(match.Groups[1].Value);
        var month = int.Parse(match.Groups[2].Value);
        if (year is < 2000 or > 2100)
        {
            return false;
        }

        monthStart = new DateOnly(year, month, 1);
        monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        return true;
    }

    public static void ValidateCreate(
        CreateActualVolumeRequest? request,
        out string normalizedPeriod,
        out DateOnly monthStart,
        out DateOnly monthEnd,
        out string? trimmedNotes,
        out List<NormalizedActualVolumeItem> normalizedItems)
    {
        var errors = new Dictionary<string, string[]>();
        normalizedPeriod = string.Empty;
        monthStart = default;
        monthEnd = default;
        trimmedNotes = null;
        normalizedItems = [];

        if (request is null)
        {
            errors["request"] = ["Dữ liệu yêu cầu ghi nhận sản lượng không được để trống."];
            throw new RequestValidationException(errors);
        }

        if (request.ContractId == Guid.Empty)
        {
            errors["contractId"] = ["Vui lòng chọn hợp đồng để ghi nhận sản lượng thực tế."];
        }

        if (!TryParseBillingPeriodBounds(request.BillingPeriod, out normalizedPeriod, out monthStart, out monthEnd))
        {
            errors["billingPeriod"] = ["Kỳ vận hành phải đúng định dạng YYYY-MM (ví dụ 2026-12)."];
        }

        ValidatePeriodAndItems(
            request.PeriodFrom,
            request.PeriodTo,
            monthStart,
            monthEnd,
            request.Notes,
            request.Items,
            errors,
            out trimmedNotes,
            out normalizedItems);

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    public static void ValidateUpdate(
        UpdateActualVolumeRequest? request,
        string existingBillingPeriod,
        out DateOnly monthStart,
        out DateOnly monthEnd,
        out string? trimmedNotes,
        out List<NormalizedActualVolumeItem> normalizedItems)
    {
        var errors = new Dictionary<string, string[]>();
        trimmedNotes = null;
        normalizedItems = [];

        TryParseBillingPeriodBounds(existingBillingPeriod, out _, out monthStart, out monthEnd);

        if (request is null)
        {
            errors["request"] = ["Dữ liệu cập nhật sản lượng không được để trống."];
            throw new RequestValidationException(errors);
        }

        ValidatePeriodAndItems(
            request.PeriodFrom,
            request.PeriodTo,
            monthStart,
            monthEnd,
            request.Notes,
            request.Items,
            errors,
            out trimmedNotes,
            out normalizedItems);

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    private static void ValidatePeriodAndItems(
        DateOnly periodFrom,
        DateOnly periodTo,
        DateOnly monthStart,
        DateOnly monthEnd,
        string? notes,
        IReadOnlyList<ActualVolumeItemInput>? items,
        Dictionary<string, string[]> errors,
        out string? trimmedNotes,
        out List<NormalizedActualVolumeItem> normalizedItems)
    {
        trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        normalizedItems = [];

        if (periodFrom == default)
        {
            errors["periodFrom"] = ["Ngày bắt đầu kỳ sản lượng là bắt buộc."];
        }

        if (periodTo == default)
        {
            errors["periodTo"] = ["Ngày kết thúc kỳ sản lượng là bắt buộc."];
        }
        else if (periodFrom != default && periodTo < periodFrom)
        {
            errors["periodTo"] = ["Ngày kết thúc kỳ sản lượng phải lớn hơn hoặc bằng ngày bắt đầu."];
        }

        if (monthStart != default && periodFrom != default && periodTo != default && periodTo >= periodFrom)
        {
            if (periodFrom < monthStart || periodTo > monthEnd)
            {
                errors["periodFrom"] = [$"Khoảng ngày kỳ sản lượng phải nằm trọn trong tháng {monthStart:MM/yyyy} ({monthStart:dd/MM/yyyy} - {monthEnd:dd/MM/yyyy})."];
            }
        }

        if (trimmedNotes is not null && trimmedNotes.Length > 1000)
        {
            errors["notes"] = ["Ghi chú kỳ sản lượng không được vượt quá 1000 ký tự."];
        }

        if (items is null || items.Count == 0)
        {
            errors["items"] = ["Bản ghi sản lượng phải có ít nhất 1 dòng dịch vụ."];
            return;
        }

        if (items.Count > 200)
        {
            errors["items"] = ["Mỗi kỳ sản lượng không được vượt quá 200 dòng dịch vụ."];
            return;
        }

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var code = item.ServiceCode?.Trim().ToUpperInvariant() ?? string.Empty;
            var name = item.ServiceName?.Trim() ?? string.Empty;
            var refNo = string.IsNullOrWhiteSpace(item.ReferenceNo) ? null : item.ReferenceNo.Trim();
            var itemNotes = string.IsNullOrWhiteSpace(item.Notes) ? null : item.Notes.Trim();

            if (code.Length is < 2 or > 50)
            {
                errors[$"items[{i}].serviceCode"] = [$"Mã dịch vụ tại dòng {i + 1} phải dài từ 2 đến 50 ký tự."];
            }

            if (name.Length is < 2 or > 250)
            {
                errors[$"items[{i}].serviceName"] = [$"Tên dịch vụ tại dòng {i + 1} phải dài từ 2 đến 250 ký tự."];
            }

            var normalizedCategory = string.Empty;
            if (!ServiceCategories.IsValid(item.ServiceCategory))
            {
                errors[$"items[{i}].serviceCategory"] = [$"Nhóm dịch vụ tại dòng {i + 1} không hợp lệ."];
            }
            else
            {
                normalizedCategory = ServiceCategories.Normalize(item.ServiceCategory);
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

            if (item.Quantity <= 0
                || item.Quantity > 999_999_999_999.999m
                || decimal.Round(item.Quantity, 3) != item.Quantity)
            {
                errors[$"items[{i}].quantity"] = [$"Số lượng tại dòng {i + 1} phải lớn hơn 0 và tối đa 3 chữ số thập phân."];
            }

            if (item.OperationDate.HasValue && periodFrom != default && periodTo != default)
            {
                if (item.OperationDate.Value < periodFrom || item.OperationDate.Value > periodTo)
                {
                    errors[$"items[{i}].operationDate"] = [$"Ngày thực hiện tại dòng {i + 1} phải nằm trong khoảng {periodFrom:dd/MM/yyyy} - {periodTo:dd/MM/yyyy}."];
                }
            }

            if (refNo is not null && refNo.Length > 100)
            {
                errors[$"items[{i}].referenceNo"] = [$"Số chứng từ tham chiếu tại dòng {i + 1} không được vượt quá 100 ký tự."];
            }

            if (itemNotes is not null && itemNotes.Length > 500)
            {
                errors[$"items[{i}].notes"] = [$"Ghi chú tại dòng {i + 1} không được vượt quá 500 ký tự."];
            }

            if (errors.Count == 0)
            {
                normalizedItems.Add(new NormalizedActualVolumeItem(
                    code,
                    name,
                    normalizedCategory,
                    normalizedUnit,
                    item.Quantity,
                    item.OperationDate,
                    refNo,
                    itemNotes,
                    item.PriceListItemId,
                    i + 1));
            }
        }
    }
}

public sealed record NormalizedActualVolumeItem(
    string ServiceCode,
    string ServiceName,
    string ServiceCategory,
    string UnitOfMeasure,
    decimal Quantity,
    DateOnly? OperationDate,
    string? ReferenceNo,
    string? Notes,
    Guid? PriceListItemId,
    int SortOrder);
