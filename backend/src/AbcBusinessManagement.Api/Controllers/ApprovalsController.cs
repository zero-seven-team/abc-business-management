using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AbcBusinessManagement.Api.Controllers;

[ApiController]
[Route("api/approvals")]
[Authorize]
public sealed class ApprovalsController(IWorkflowEngineService workflowEngineService) : ControllerBase
{
    [HttpGet("pending")]
    [ProducesResponseType(typeof(PagedResult<PendingApprovalItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetPending(
        [FromQuery] string? documentTypeCode = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await workflowEngineService.GetPendingApprovalsAsync(
            new PendingApprovalQueryRequest
            {
                DocumentTypeCode = documentTypeCode,
                Search = search,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("instances/{instanceId:guid}")]
    [ProducesResponseType(typeof(WorkflowInstanceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetInstanceById(
        Guid instanceId,
        CancellationToken cancellationToken = default)
    {
        var instance = await workflowEngineService.GetInstanceByIdAsync(instanceId, cancellationToken);
        return Ok(instance);
    }

    [HttpGet("by-document")]
    [ProducesResponseType(typeof(IReadOnlyList<WorkflowInstanceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByDocument(
        [FromQuery] string documentTypeCode,
        [FromQuery] Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var instances = await workflowEngineService.GetInstancesByDocumentAsync(
            documentTypeCode,
            documentId,
            cancellationToken);

        return Ok(instances);
    }

    [HttpGet("progress")]
    [ProducesResponseType(typeof(DocumentApprovalProgressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProgress(
        [FromQuery] string documentTypeCode,
        [FromQuery] Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var progress = await workflowEngineService.GetDocumentProgressAsync(
            documentTypeCode,
            documentId,
            cancellationToken);

        return Ok(progress);
    }

    [HttpPost("instances/{instanceId:guid}/steps/{stepInstanceId:guid}/approve")]
    [ProducesResponseType(typeof(ApprovalActionResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApproveStep(
        Guid instanceId,
        Guid stepInstanceId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ApprovalDecisionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workflowEngineService.ApproveStepAsync(
            instanceId,
            stepInstanceId,
            request ?? new ApprovalDecisionRequest(),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("instances/{instanceId:guid}/steps/{stepInstanceId:guid}/reject")]
    [ProducesResponseType(typeof(ApprovalActionResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RejectStep(
        Guid instanceId,
        Guid stepInstanceId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ApprovalDecisionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workflowEngineService.RejectStepAsync(
            instanceId,
            stepInstanceId,
            request ?? new ApprovalDecisionRequest(),
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("instances/{instanceId:guid}/steps/{stepInstanceId:guid}/request-revision")]
    [ProducesResponseType(typeof(ApprovalActionResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RequestRevision(
        Guid instanceId,
        Guid stepInstanceId,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ApprovalDecisionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var result = await workflowEngineService.RequestRevisionAsync(
            instanceId,
            stepInstanceId,
            request ?? new ApprovalDecisionRequest(),
            cancellationToken);

        return Ok(result);
    }
}
