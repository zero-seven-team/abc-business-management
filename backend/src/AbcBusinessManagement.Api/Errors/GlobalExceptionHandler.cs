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
                Detail = "Vui lòng kiểm tra lại các trường thông tin đã nhập."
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
            "TOKEN_REVOKED" => (401, "Phiên đăng nhập không còn hiệu lực."),
            "ACCOUNT_LOCKED" => (403, "Tài khoản đã bị khóa."),
            "FORBIDDEN" => (403, "Không có quyền truy cập."),
            "APPROVAL_NOT_ASSIGNEE" => (403, "Không có quyền xử lý bước phê duyệt này."),
            "CUSTOMER_NOT_FOUND" => (404, "Không tìm thấy khách hàng."),
            "CONTRACT_NOT_FOUND" => (404, "Không tìm thấy hợp đồng."),
            "USER_NOT_FOUND" => (404, "Không tìm thấy người dùng."),
            "ATTACHMENT_NOT_FOUND" => (404, "Không tìm thấy tệp đính kèm."),
            "DOCUMENT_TYPE_NOT_FOUND" => (404, "Không tìm thấy loại hồ sơ."),
            "DOCUMENT_NOT_FOUND" => (404, "Không tìm thấy hồ sơ."),
            "WORKFLOW_DEFINITION_NOT_FOUND" => (404, "Không tìm thấy quy trình phê duyệt."),
            "WORKFLOW_INSTANCE_NOT_FOUND" => (404, "Không tìm thấy phiên phê duyệt."),
            "NOTIFICATION_NOT_FOUND" => (404, "Không tìm thấy thông báo."),
            "OUTBOX_EVENT_NOT_FOUND" => (404, "Không tìm thấy sự kiện hệ thống."),
            "CUSTOMER_INACTIVE" => (422, "Khách hàng không đủ điều kiện lập hợp đồng."),
            "CONTRACT_EDIT_FORBIDDEN" => (422, "Hợp đồng không ở trạng thái cho phép chỉnh sửa."),
            "CONTRACT_DELETE_FORBIDDEN" => (422, "Không thể xóa hợp đồng ở trạng thái hiện tại."),
            "SELF_LOCK_FORBIDDEN" => (422, "Không thể tự khóa tài khoản đang đăng nhập."),
            "LAST_ADMIN_LOCK_FORBIDDEN" => (422, "Không thể khóa Quản trị viên cuối cùng."),
            "ADMIN_ROLE_CHANGE_FORBIDDEN" => (422, "Không thể hạ vai trò Quản trị hệ thống."),
            "INVALID_WORKFLOW_STEPS" => (422, "Cấu hình các bước phê duyệt không hợp lệ."),
            "WORKFLOW_DEFINITION_IMMUTABLE" => (422, "Không thể chỉnh sửa trực tiếp quy trình đang áp dụng hoặc đã sử dụng."),
            "WORKFLOW_NOT_REQUIRED" => (422, "Loại hồ sơ không áp dụng quy trình phê duyệt."),
            "INVALID_STEP_ASSIGNEE" => (422, "Người phê duyệt được phân công không hợp lệ."),
            "CONTRACT_SUBMIT_FORBIDDEN" => (422, "Hợp đồng không đủ điều kiện gửi duyệt."),
            "CONTRACT_ATTACHMENT_REQUIRED" => (422, "Hợp đồng chưa có tệp đính kèm."),
            "CONTRACT_REJECTED_IMMUTABLE" => (422, "Hợp đồng đã bị từ chối không thể chỉnh sửa hoặc gửi duyệt lại."),
            "CONTRACT_CLONE_FORBIDDEN" => (422, "Hợp đồng không ở trạng thái cho phép nhân bản."),
            "OUTBOX_EVENT_RETRY_FORBIDDEN" => (422, "Không thể thử gửi lại sự kiện ở trạng thái hiện tại."),
            "COMMENT_REQUIRED" => (422, "Thiếu lý do bắt buộc khi xử lý phê duyệt."),
            "CONTRACT_CODE_CONFLICT" => (409, "Xung đột cấp mã hợp đồng."),
            "CUSTOMER_CODE_EXISTS" => (409, "Mã khách hàng đã tồn tại."),
            "USER_CONFLICT" => (409, "Thông tin tài khoản đã tồn tại."),
            "DOCUMENT_TYPE_CODE_EXISTS" => (409, "Mã loại hồ sơ đã tồn tại."),
            "WORKFLOW_ALREADY_IN_PROGRESS" => (409, "Hồ sơ đang trong quy trình phê duyệt."),
            "APPROVAL_STEP_NOT_ACTIONABLE" => (409, "Bước phê duyệt không ở trạng thái có thể xử lý."),
            "CONCURRENCY_CONFLICT" => (409, "Xung đột cập nhật dữ liệu đồng thời."),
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
        if (exception.ErrorCode is
            "CUSTOMER_INACTIVE" or
            "INVALID_ATTACHMENT" or
            "CUSTOMER_CODE_EXISTS" or
            "DOCUMENT_TYPE_CODE_EXISTS" or
            "COMMENT_REQUIRED" or
            "INVALID_WORKFLOW_STEPS" or
            "CONTRACT_ATTACHMENT_REQUIRED")
        {
            var field = exception.ErrorCode switch
            {
                "CUSTOMER_INACTIVE" => "customerId",
                "CUSTOMER_CODE_EXISTS" => "customerCode",
                "DOCUMENT_TYPE_CODE_EXISTS" => "code",
                "COMMENT_REQUIRED" => "comment",
                "INVALID_WORKFLOW_STEPS" => "steps",
                "CONTRACT_ATTACHMENT_REQUIRED" => "attachments",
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
