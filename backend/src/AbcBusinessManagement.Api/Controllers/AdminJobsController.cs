using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AbcBusinessManagement.Api.Controllers;

[ApiController]
[Route("api/admin/jobs")]
[Authorize(Roles = RoleConstants.Admin)]
public sealed class AdminJobsController(IContractLifecycleService contractLifecycleService) : ControllerBase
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
}
