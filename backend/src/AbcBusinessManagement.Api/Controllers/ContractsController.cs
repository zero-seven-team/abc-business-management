using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AbcBusinessManagement.Api.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize]
public sealed class ContractsController(
    IContractService contractService,
    IContractAttachmentService contractAttachmentService) : ControllerBase
{
    private const long MaxMultipartRequestSizeBytes = 100L * 1024L * 1024L;

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ContractSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetContracts(
        [FromQuery] string? search,
        [FromQuery] Guid? customerId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = "createdAt",
        [FromQuery] string? sortDir = "desc",
        CancellationToken cancellationToken = default)
    {
        var result = await contractService.GetContractsAsync(
            new ContractQueryRequest
            {
                Search = search,
                CustomerId = customerId,
                Status = status,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDir = sortDir
            },
            cancellationToken);

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(typeof(ContractDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateDraft(
        [FromBody] CreateContractRequest request,
        CancellationToken cancellationToken)
    {
        var created = await contractService.CreateDraftAsync(request, cancellationToken);
        return Created($"/api/contracts/{created.Id}", created);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ContractDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var contract = await contractService.GetByIdAsync(id, cancellationToken);
        return Ok(contract);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(typeof(ContractDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateContractRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await contractService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await contractService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/attachments")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxMultipartRequestSizeBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxMultipartRequestSizeBytes)]
    [ProducesResponseType(typeof(UploadContractAttachmentsResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UploadAttachments(
        Guid id,
        [FromForm] List<IFormFile>? files,
        CancellationToken cancellationToken)
    {
        var resolvedFiles = files is { Count: > 0 }
            ? files
            : Request.HasFormContentType
                ? Request.Form.Files.ToList()
                : [];

        var items = resolvedFiles.Select(file => new AttachmentFileUploadItem
        {
            FileName = file.FileName,
            ContentType = file.ContentType,
            Length = file.Length,
            OpenReadStream = file.OpenReadStream
        }).ToList();

        var result = await contractAttachmentService.UploadAttachmentsAsync(id, items, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpGet("{id:guid}/attachments/{attachmentId:guid}/download")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAttachment(
        Guid id,
        Guid attachmentId,
        CancellationToken cancellationToken)
    {
        var download = await contractAttachmentService.DownloadAttachmentAsync(id, attachmentId, cancellationToken);
        return File(download.Content, download.ContentType, download.FileName);
    }

    [HttpDelete("{id:guid}/attachments/{attachmentId:guid}")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DeleteAttachment(
        Guid id,
        Guid attachmentId,
        CancellationToken cancellationToken)
    {
        await contractAttachmentService.DeleteAttachmentAsync(id, attachmentId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(typeof(SubmitContractResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(SubmitContractResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Submit(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] SubmitContractRequest? request = null,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey = null,
        CancellationToken cancellationToken = default)
    {
        var result = await contractService.SubmitAsync(id, request, idempotencyKey, cancellationToken);
        if (result.IsIdempotentReplay)
        {
            return Ok(result);
        }

        return Created($"/api/approvals/instances/{result.WorkflowInstance.Id}", result);
    }

    [HttpPost("{id:guid}/clone")]
    [Authorize(Roles = RoleConstants.SalesOrAdmin)]
    [ProducesResponseType(typeof(ContractDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Clone(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var cloned = await contractService.CloneAsync(id, cancellationToken);
        return Created($"/api/contracts/{cloned.Id}", cloned);
    }
}
