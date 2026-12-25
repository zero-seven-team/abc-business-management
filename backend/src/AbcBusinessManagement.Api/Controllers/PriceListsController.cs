using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.PriceLists;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AbcBusinessManagement.Api.Controllers;

[ApiController]
[Route("api/price-lists")]
[Authorize]
public sealed class PriceListsController(IPriceListService priceListService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PriceListSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPriceLists(
        [FromQuery] PriceListQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var result = await priceListService.GetPriceListsAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("service-catalog")]
    [ProducesResponseType(typeof(ServiceCatalogResponse), StatusCodes.Status200OK)]
    public IActionResult GetServiceCatalog()
    {
        return Ok(priceListService.GetServiceCatalog());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PriceListDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await priceListService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(typeof(PriceListDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create(
        [FromBody] CreatePriceListRequest request,
        CancellationToken cancellationToken = default)
    {
        var created = await priceListService.CreateAsync(request, cancellationToken);
        return Created($"/api/price-lists/{created.Id}", created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(typeof(PriceListDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdatePriceListRequest request,
        CancellationToken cancellationToken = default)
    {
        var updated = await priceListService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        await priceListService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(typeof(SubmitPriceListResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(SubmitPriceListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Submit(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SubmitPriceListRequest? request = null,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        var result = await priceListService.SubmitAsync(id, request, idempotencyKey, cancellationToken);
        if (result.IsIdempotentReplay)
        {
            return Ok(result);
        }

        return Created($"/api/approvals/instances/{result.WorkflowInstance.Id}", result);
    }

    [HttpPost("{id:guid}/new-version")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(typeof(PriceListDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateNewVersion(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreatePriceListVersionRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        var created = await priceListService.CreateNewVersionAsync(id, request, cancellationToken);
        return Created($"/api/price-lists/{created.Id}", created);
    }
}
