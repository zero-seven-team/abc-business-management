using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.ActualVolumes;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AbcBusinessManagement.Api.Controllers;

[ApiController]
[Route("api/actual-volumes")]
[Authorize]
public sealed class ActualVolumesController(IActualVolumeService actualVolumeService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ActualVolumeSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActualVolumes(
        [FromQuery] ActualVolumeQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var result = await actualVolumeService.GetActualVolumesAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("contracts/{contractId:guid}/suggested-services")]
    [ProducesResponseType(typeof(ContractSuggestedServicesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSuggestedServices(
        Guid contractId,
        [FromQuery] DateOnly? asOfDate = null,
        CancellationToken cancellationToken = default)
    {
        var result = await actualVolumeService.GetSuggestedServicesAsync(contractId, asOfDate, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ActualVolumeDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await actualVolumeService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = RoleConstants.OperationsOrAdmin)]
    [ProducesResponseType(typeof(ActualVolumeDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreateActualVolumeRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await actualVolumeService.CreateAsync(request, cancellationToken);
        return Created($"/api/actual-volumes/{created.Id}", created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleConstants.OperationsOrAdmin)]
    [ProducesResponseType(typeof(ActualVolumeDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateActualVolumeRequest request,
        CancellationToken cancellationToken = default)
    {
        var updated = await actualVolumeService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleConstants.OperationsOrAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        await actualVolumeService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/reconcile")]
    [Authorize(Roles = RoleConstants.OperationsAccountingOrAdmin)]
    [ProducesResponseType(typeof(ActualVolumeDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Reconcile(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActualVolumeTransitionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var updated = await actualVolumeService.ReconcileAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:guid}/reopen-draft")]
    [Authorize(Roles = RoleConstants.OperationsAccountingOrAdmin)]
    [ProducesResponseType(typeof(ActualVolumeDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ReopenDraft(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReopenActualVolumeDraftRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var updated = await actualVolumeService.ReopenDraftAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:guid}/lock")]
    [Authorize(Roles = RoleConstants.OperationsManagementOrAdmin)]
    [ProducesResponseType(typeof(ActualVolumeDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Lock(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ActualVolumeTransitionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var updated = await actualVolumeService.LockAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:guid}/unlock")]
    [Authorize(Roles = RoleConstants.ManagementOrAdmin)]
    [ProducesResponseType(typeof(ActualVolumeDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Unlock(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] UnlockActualVolumeRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var updated = await actualVolumeService.UnlockAsync(id, request, cancellationToken);
        return Ok(updated);
    }
}
