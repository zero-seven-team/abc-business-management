using AbcBusinessManagement.Application.DTOs.Outbox;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbcBusinessManagement.Api.Controllers;

[ApiController]
[Route("api/admin/outbox-events")]
[Authorize(Roles = RoleConstants.Admin)]
public sealed class OutboxAdminController(IOutboxAdminService outboxAdminService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(OutboxEventPagedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetEvents(
        [FromQuery] string? status = null,
        [FromQuery] string? eventType = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await outboxAdminService.GetEventsAsync(
            new OutboxEventQueryRequest
            {
                Status = status,
                EventType = eventType,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{id:guid}/retry")]
    [ProducesResponseType(typeof(OutboxEventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RetryEvent(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await outboxAdminService.RetryEventAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost("process-now")]
    [ProducesResponseType(typeof(OutboxProcessBatchResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ProcessNow(CancellationToken cancellationToken = default)
    {
        var result = await outboxAdminService.ProcessNowAsync(cancellationToken);
        return Ok(result);
    }
}
