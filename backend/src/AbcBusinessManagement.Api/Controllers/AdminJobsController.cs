using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbcBusinessManagement.Api.Controllers;

[ApiController]
[Route("api/admin/jobs")]
[Authorize(Roles = RoleConstants.Admin)]
public sealed class AdminJobsController(
    IContractLifecycleService contractLifecycleService,
    IDocumentLifecycleService documentLifecycleService) : ControllerBase
{
    [HttpPost("contract-lifecycle/run")]
    [ProducesResponseType(typeof(ContractLifecycleRunResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RunContractLifecycle(CancellationToken cancellationToken = default)
    {
        var result = await contractLifecycleService.RunAsync(
            asOfDate: null,
            isManualTrigger: true,
            cancellationToken: cancellationToken);

        return Ok(result);
    }

    [HttpPost("document-lifecycle/run")]
    [ProducesResponseType(typeof(DocumentLifecycleRunResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RunDocumentLifecycle(
        [FromQuery] DateOnly? asOfDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await documentLifecycleService.RunAsync(
            asOfDate: asOfDate,
            isManualTrigger: true,
            cancellationToken: cancellationToken);

        return Ok(result);
    }
}
