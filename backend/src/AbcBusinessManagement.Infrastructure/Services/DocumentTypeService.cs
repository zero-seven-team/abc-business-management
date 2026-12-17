using System.Text.RegularExpressions;
using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Workflows;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed partial class DocumentTypeService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    ILogger<DocumentTypeService> logger) : IDocumentTypeService
{
    public async Task<IReadOnlyList<DocumentTypeResponse>> GetAllAsync(
        bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.DocumentTypes.AsNoTracking().AsQueryable();

        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        return await query
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Code)
            .Select(x => new DocumentTypeResponse
            {
                Id = x.Id,
                Code = x.Code,
                Name = x.Name,
                CodePrefix = x.CodePrefix,
                RequiresApproval = x.RequiresApproval,
                RequiresESign = x.RequiresESign,
                IsActive = x.IsActive,
                Description = x.Description,
                ActiveWorkflowDefinitionId = x.WorkflowDefinitions
                    .Where(w => w.IsActive)
                    .OrderByDescending(w => w.Version)
                    .Select(w => (Guid?)w.Id)
                    .FirstOrDefault(),
                ActiveWorkflowName = x.WorkflowDefinitions
                    .Where(w => w.IsActive)
                    .OrderByDescending(w => w.Version)
                    .Select(w => w.Name)
                    .FirstOrDefault(),
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<DocumentTypeResponse> CreateAsync(
        CreateDocumentTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateCreateRequest(request, out var code, out var name, out var codePrefix, out var description);

        var codeExists = await dbContext.DocumentTypes
            .AsNoTracking()
            .AnyAsync(x => x.Code == code, cancellationToken);

        if (codeExists)
        {
            throw new DomainException(
                "DOCUMENT_TYPE_CODE_EXISTS",
                $"Mã loại hồ sơ '{code}' đã tồn tại trong hệ thống.");
        }

        var now = DateTime.UtcNow;
        var entity = new DocumentType
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            CodePrefix = codePrefix,
            RequiresApproval = request.RequiresApproval,
            RequiresESign = request.RequiresESign,
            IsActive = true,
            Description = description,
            CreatedAt = now,
            UpdatedAt = null
        };

        dbContext.DocumentTypes.Add(entity);
        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.DocumentType,
            EntityId = entity.Id,
            EntityCode = entity.Code,
            Action = AuditActionConstants.Actions.Create,
            PreviousStatus = null,
            NewStatus = "Active",
            NewValues = CreateSnapshot(entity),
            Note = $"Tạo mới loại hồ sơ {entity.Code} ({entity.Name})."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsCodeUniqueViolation(ex))
        {
            throw new DomainException(
                "DOCUMENT_TYPE_CODE_EXISTS",
                $"Mã loại hồ sơ '{code}' đã tồn tại trong hệ thống.");
        }

        logger.LogInformation(
            "Created document type {Code} ({Id}) by {Actor}",
            entity.Code,
            entity.Id,
            currentUserService.ActorDisplay);

        return MapToResponse(entity, null);
    }

    public async Task<DocumentTypeResponse> UpdateAsync(
        Guid id,
        UpdateDocumentTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateUpdateRequest(request, out var name, out var codePrefix, out var description);

        var entity = await dbContext.DocumentTypes
            .Include(x => x.WorkflowDefinitions)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            throw new DomainException(
                "DOCUMENT_TYPE_NOT_FOUND",
                $"Không tìm thấy loại hồ sơ với mã định danh '{id}'.");
        }

        var oldSnapshot = CreateSnapshot(entity);
        var previousStatus = entity.IsActive ? "Active" : "Inactive";

        entity.Name = name;
        entity.CodePrefix = codePrefix;
        entity.RequiresApproval = request.RequiresApproval;
        entity.RequiresESign = request.RequiresESign;
        entity.IsActive = request.IsActive;
        entity.Description = description;
        entity.UpdatedAt = DateTime.UtcNow;

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.DocumentType,
            EntityId = entity.Id,
            EntityCode = entity.Code,
            Action = AuditActionConstants.Actions.Update,
            PreviousStatus = previousStatus,
            NewStatus = entity.IsActive ? "Active" : "Inactive",
            OldValues = oldSnapshot,
            NewValues = CreateSnapshot(entity),
            Note = $"Cập nhật cấu hình loại hồ sơ {entity.Code} ({entity.Name})."
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Updated document type {Code} ({Id}) by {Actor}",
            entity.Code,
            entity.Id,
            currentUserService.ActorDisplay);

        var activeWorkflow = entity.WorkflowDefinitions
            .Where(w => w.IsActive)
            .OrderByDescending(w => w.Version)
            .FirstOrDefault();

        return MapToResponse(entity, activeWorkflow);
    }

    private static void ValidateCreateRequest(
        CreateDocumentTypeRequest request,
        out string code,
        out string name,
        out string codePrefix,
        out string? description)
    {
        var errors = new Dictionary<string, string[]>();

        code = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
        {
            errors["code"] = ["Mã loại hồ sơ không được để trống."];
        }
        else if (code.Length > 50 || !DocumentTypeCodeRegex().IsMatch(code))
        {
            errors["code"] = ["Mã loại hồ sơ chỉ gồm chữ in hoa, chữ số hoặc dấu gạch dưới (2-50 ký tự)."];
        }

        ValidateCommonFields(request.Name, request.CodePrefix, request.Description, errors, out name, out codePrefix, out description);

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    private static void ValidateUpdateRequest(
        UpdateDocumentTypeRequest request,
        out string name,
        out string codePrefix,
        out string? description)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateCommonFields(request.Name, request.CodePrefix, request.Description, errors, out name, out codePrefix, out description);

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    private static void ValidateCommonFields(
        string? rawName,
        string? rawCodePrefix,
        string? rawDescription,
        Dictionary<string, string[]> errors,
        out string name,
        out string codePrefix,
        out string? description)
    {
        name = (rawName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            errors["name"] = ["Tên loại hồ sơ không được để trống."];
        }
        else if (name.Length > 150)
        {
            errors["name"] = ["Tên loại hồ sơ không được vượt quá 150 ký tự."];
        }

        codePrefix = (rawCodePrefix ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(codePrefix))
        {
            errors["codePrefix"] = ["Tiền tố mã chứng từ không được để trống."];
        }
        else if (codePrefix.Length > 20 || !CodePrefixRegex().IsMatch(codePrefix))
        {
            errors["codePrefix"] = ["Tiền tố mã chứng từ chỉ gồm chữ in hoa hoặc chữ số (1-20 ký tự)."];
        }

        description = string.IsNullOrWhiteSpace(rawDescription) ? null : rawDescription.Trim();
        if (description is not null && description.Length > 500)
        {
            errors["description"] = ["Mô tả loại hồ sơ không được vượt quá 500 ký tự."];
        }
    }

    private static object CreateSnapshot(DocumentType entity) => new
    {
        entity.Code,
        entity.Name,
        entity.CodePrefix,
        entity.RequiresApproval,
        entity.RequiresESign,
        entity.IsActive,
        entity.Description
    };

    private static DocumentTypeResponse MapToResponse(DocumentType entity, WorkflowDefinition? activeWorkflow) => new()
    {
        Id = entity.Id,
        Code = entity.Code,
        Name = entity.Name,
        CodePrefix = entity.CodePrefix,
        RequiresApproval = entity.RequiresApproval,
        RequiresESign = entity.RequiresESign,
        IsActive = entity.IsActive,
        Description = entity.Description,
        ActiveWorkflowDefinitionId = activeWorkflow?.Id,
        ActiveWorkflowName = activeWorkflow?.Name,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };

    private static bool IsCodeUniqueViolation(DbUpdateException exception)
    {
        if (exception.InnerException is PostgresException pgException)
        {
            return pgException.SqlState == PostgresErrorCodes.UniqueViolation &&
                   (string.IsNullOrEmpty(pgException.ConstraintName) ||
                    pgException.ConstraintName.Contains("document_types_code", StringComparison.OrdinalIgnoreCase));
        }

        return false;
    }

    [GeneratedRegex("^[A-Z0-9_]{2,50}$")]
    private static partial Regex DocumentTypeCodeRegex();

    [GeneratedRegex("^[A-Z0-9]{1,20}$")]
    private static partial Regex CodePrefixRegex();
}
