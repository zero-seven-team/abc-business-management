using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AbcBusinessManagement.Api.Errors;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            RequestValidationException validation => new ValidationProblemDetails(validation.Errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Dữ liệu đầu vào không hợp lệ.",
                Detail = "Vui lòng kiểm tra lại các trường thông tin hợp đồng."
            },
            DomainException domain => FromDomainException(domain),
            BadHttpRequestException badRequest => ProblemResponse.FromStatusCode(badRequest.StatusCode),
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Lỗi hệ thống.",
                Detail = "Không thể xử lý yêu cầu. Vui lòng thử lại sau.",
                Extensions = { ["errorCode"] = "INTERNAL_SERVER_ERROR" }
            }
        };

        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Request failed with status {StatusCode}", problem.Status);
        }
        else
        {
            problem.Extensions.TryGetValue("errorCode", out var errorCode);
            logger.LogWarning("Request rejected with status {StatusCode}, code {ErrorCode}",
                problem.Status, errorCode);
        }

        await ProblemResponse.WriteAsync(context, problem, cancellationToken);
        return true;
    }

    private static ProblemDetails FromDomainException(DomainException exception)
    {
        var (status, title) = exception.ErrorCode switch
        {
            "INVALID_CREDENTIALS" => (401, "Đăng nhập không thành công."),
            "UNAUTHORIZED" => (401, "Chưa xác thực truy cập."),
            "TOKEN_EXPIRED" => (401, "Phiên đăng nhập đã hết hạn."),
            "ACCOUNT_LOCKED" => (403, "Tài khoản đã bị khóa."),
            "FORBIDDEN" => (403, "Không có quyền truy cập."),
            "CUSTOMER_NOT_FOUND" => (404, "Không tìm thấy khách hàng."),
            "CONTRACT_NOT_FOUND" => (404, "Không tìm thấy hợp đồng."),
            "USER_NOT_FOUND" => (404, "Không tìm thấy người dùng."),
            "ATTACHMENT_NOT_FOUND" => (404, "Không tìm thấy tệp đính kèm."),
            "CUSTOMER_INACTIVE" => (422, "Khách hàng không đủ điều kiện lập hợp đồng."),
            "CONTRACT_EDIT_FORBIDDEN" => (422, "Hợp đồng không ở trạng thái cho phép chỉnh sửa."),
            "SELF_LOCK_FORBIDDEN" => (422, "Không thể tự khóa tài khoản đang đăng nhập."),
            "CONTRACT_CODE_CONFLICT" => (409, "Xung đột cấp mã hợp đồng."),
            "CUSTOMER_CODE_EXISTS" => (409, "Mã khách hàng đã tồn tại."),
            "USER_CONFLICT" => (409, "Thông tin tài khoản đã tồn tại."),
            "INVALID_ATTACHMENT" => (400, "Tệp đính kèm không hợp lệ."),
            _ => (422, "Yêu cầu không đáp ứng quy tắc nghiệp vụ.")
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = exception.Message,
            Extensions = { ["errorCode"] = exception.ErrorCode }
        };
        if (exception.ErrorCode is "CUSTOMER_INACTIVE" or "INVALID_ATTACHMENT" or "CUSTOMER_CODE_EXISTS")
        {
            var field = exception.ErrorCode switch
            {
                "CUSTOMER_INACTIVE" => "customerId",
                "CUSTOMER_CODE_EXISTS" => "customerCode",
                _ => "files"
            };
            problem.Extensions["errors"] = new Dictionary<string, string[]>
            {
                [field] = [exception.Message]
            };
        }
        return problem;
    }
}
