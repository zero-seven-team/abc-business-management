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

public sealed class WorkflowDefinitionService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    ILogger<WorkflowDefinitionService> logger) : IWorkflowDefinitionService
{
    public async Task<IReadOnlyList<WorkflowDefinitionResponse>> GetAllAsync(
        string? documentTypeCode = null,
        bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.WorkflowDefinitions
            .AsNoTracking()
            .Include(x => x.DocumentType)
            .Include(x => x.Steps)
                .ThenInclude(s => s.DefaultAssigneeUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(documentTypeCode))
        {
            var normalizedCode = documentTypeCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.DocumentType != null && x.DocumentType.Code == normalizedCode);
        }

        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        var definitions = await query
            .OrderBy(x => x.DocumentType!.Code)
            .ThenByDescending(x => x.IsActive)
            .ThenByDescending(x => x.Version)
            .ToListAsync(cancellationToken);

        return definitions.Select(MapToResponse).ToList();
    }

    public async Task<WorkflowDefinitionResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var definition = await dbContext.WorkflowDefinitions
            .AsNoTracking()
            .Include(x => x.DocumentType)
            .Include(x => x.Steps)
                .ThenInclude(s => s.DefaultAssigneeUser)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (definition is null)
        {
            throw new DomainException(
                "WORKFLOW_DEFINITION_NOT_FOUND",
                $"Không tìm thấy định nghĩa quy trình với mã định danh '{id}'.");
        }

        return MapToResponse(definition);
    }

    public async Task<IReadOnlyList<WorkflowAssigneeOptionResponse>> GetEligibleAssigneesAsync(
        string? role = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Users
            .AsNoTracking()
            .Where(u => u.Status == User.ActiveStatus);

        if (!string.IsNullOrWhiteSpace(role))
        {
            var trimmedRole = role.Trim();
            if (!RoleConstants.IsValid(trimmedRole))
            {
                return [];
            }

            var normalizedRole = RoleConstants.Normalize(trimmedRole);
            query = query.Where(u => u.Role == normalizedRole);
        }

        var users = await query
            .OrderBy(u => u.Role)
            .ThenBy(u => u.EmployeeCode)
            .ToListAsync(cancellationToken);

        return users.Select(u => new WorkflowAssigneeOptionResponse
        {
            Id = u.Id,
            EmployeeCode = u.EmployeeCode,
            FullName = u.FullName,
            Role = u.Role,
            Department = u.Department,
            ActorDisplay = u.ActorDisplay
        }).ToList();
    }

    public async Task<WorkflowDefinitionResponse> CreateAsync(
        CreateWorkflowDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateHeaderFields(request.Name, request.Description, out var name, out var description);

        var documentType = await dbContext.DocumentTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.DocumentTypeId, cancellationToken);

        if (documentType is null)
        {
            throw new DomainException(
                "DOCUMENT_TYPE_NOT_FOUND",
                $"Không tìm thấy loại hồ sơ với mã định danh '{request.DocumentTypeId}'.");
        }

        var normalizedSteps = await ValidateAndNormalizeStepsAsync(request.Steps, cancellationToken);

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM document_types WHERE id = {documentType.Id} FOR UPDATE",
                cancellationToken);
        }

        var maxVersion = await dbContext.WorkflowDefinitions
            .Where(x => x.DocumentTypeId == documentType.Id)
            .Select(x => (int?)x.Version)
            .MaxAsync(cancellationToken) ?? 0;

        var now = DateTime.UtcNow;

        if (request.ActivateImmediately)
        {
            var currentActives = await dbContext.WorkflowDefinitions
                .Where(x => x.DocumentTypeId == documentType.Id && x.IsActive)
                .ToListAsync(cancellationToken);

            foreach (var existing in currentActives)
            {
                existing.IsActive = false;
                existing.UpdatedAt = now;
            }

            if (currentActives.Count > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        var definition = new WorkflowDefinition
        {
            Id = Guid.NewGuid(),
            DocumentTypeId = documentType.Id,
            Name = name,
            Version = maxVersion + 1,
            IsActive = request.ActivateImmediately,
            Description = description,
            CreatedBy = currentUserService.ActorDisplay,
            CreatedAt = now,
            UpdatedAt = null
        };

        foreach (var step in normalizedSteps)
        {
            definition.Steps.Add(new WorkflowStepDefinition
            {
                Id = Guid.NewGuid(),
                WorkflowDefinitionId = definition.Id,
                StepOrder = step.StepOrder,
                StepName = step.StepName,
                RequiredRole = step.RequiredRole,
                DefaultAssigneeUserId = step.DefaultAssigneeUserId,
                AllowReassign = step.AllowReassign,
                CreatedAt = now
            });
        }

        dbContext.WorkflowDefinitions.Add(definition);
        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.WorkflowDefinition,
            EntityId = definition.Id,
            EntityCode = $"{documentType.Code}-v{definition.Version}",
            Action = AuditActionConstants.Actions.Create,
            PreviousStatus = null,
            NewStatus = definition.IsActive ? "Active" : "Inactive",
            NewValues = CreateSnapshot(definition, documentType.Code),
            Note = $"Khởi tạo quy trình '{definition.Name}' (v{definition.Version}, {definition.Steps.Count} bước) cho loại hồ sơ {documentType.Code}."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Quy trình phê duyệt đang được cập nhật đồng thời. Vui lòng tải lại và thử lại.");
        }

        logger.LogInformation(
            "Created workflow definition {Name} v{Version} ({Id}) for {DocumentTypeCode} (Active={IsActive}) by {Actor}",
            definition.Name,
            definition.Version,
            definition.Id,
            documentType.Code,
            definition.IsActive,
            currentUserService.ActorDisplay);

        return await GetByIdAsync(definition.Id, cancellationToken);
    }

    public async Task<WorkflowDefinitionResponse> UpdateAsync(
        Guid id,
        UpdateWorkflowDefinitionRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateHeaderFields(request.Name, request.Description, out var name, out var description);

        var definition = await dbContext.WorkflowDefinitions
            .Include(x => x.DocumentType)
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (definition is null)
        {
            throw new DomainException(
                "WORKFLOW_DEFINITION_NOT_FOUND",
                $"Không tìm thấy định nghĩa quy trình với mã định danh '{id}'.");
        }

        var hasExistingInstances = await dbContext.WorkflowInstances
            .AsNoTracking()
            .AnyAsync(x => x.WorkflowDefinitionId == definition.Id, cancellationToken);

        if (definition.IsActive || hasExistingInstances)
        {
            throw new DomainException(
                "WORKFLOW_DEFINITION_IMMUTABLE",
                "Không thể chỉnh sửa trực tiếp phiên bản quy trình đang áp dụng hoặc đã phát sinh hồ sơ trình duyệt. Vui lòng tạo phiên bản quy trình mới.");
        }

        var normalizedSteps = await ValidateAndNormalizeStepsAsync(request.Steps, cancellationToken);
        var documentTypeCode = definition.DocumentType?.Code ?? string.Empty;
        var oldSnapshot = CreateSnapshot(definition, documentTypeCode);
        var now = DateTime.UtcNow;

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM document_types WHERE id = {definition.DocumentTypeId} FOR UPDATE",
                cancellationToken);
        }

        if (definition.Steps.Count > 0)
        {
            dbContext.WorkflowStepDefinitions.RemoveRange(definition.Steps);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        definition.Name = name;
        definition.Description = description;
        definition.UpdatedAt = now;

        foreach (var step in normalizedSteps)
        {
            dbContext.WorkflowStepDefinitions.Add(new WorkflowStepDefinition
            {
                Id = Guid.NewGuid(),
                WorkflowDefinitionId = definition.Id,
                StepOrder = step.StepOrder,
                StepName = step.StepName,
                RequiredRole = step.RequiredRole,
                DefaultAssigneeUserId = step.DefaultAssigneeUserId,
                AllowReassign = step.AllowReassign,
                CreatedAt = now
            });
        }

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.WorkflowDefinition,
            EntityId = definition.Id,
            EntityCode = $"{documentTypeCode}-v{definition.Version}",
            Action = AuditActionConstants.Actions.Update,
            PreviousStatus = definition.IsActive ? "Active" : "Inactive",
            NewStatus = definition.IsActive ? "Active" : "Inactive",
            OldValues = oldSnapshot,
            NewValues = new
            {
                documentTypeCode,
                definition.Name,
                definition.Version,
                definition.IsActive,
                definition.Description,
                steps = normalizedSteps.Select(s => new
                {
                    s.StepOrder,
                    s.StepName,
                    s.RequiredRole,
                    s.DefaultAssigneeUserId,
                    s.AllowReassign
                }).ToList()
            },
            Note = $"Cập nhật quy trình '{definition.Name}' (v{definition.Version}, {normalizedSteps.Count} bước) cho loại hồ sơ {documentTypeCode}."
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Quy trình phê duyệt đang được cập nhật đồng thời. Vui lòng tải lại và thử lại.");
        }

        logger.LogInformation(
            "Updated workflow definition {Name} v{Version} ({Id}) by {Actor}",
            definition.Name,
            definition.Version,
            definition.Id,
            currentUserService.ActorDisplay);

        return await GetByIdAsync(definition.Id, cancellationToken);
    }

    public async Task<WorkflowDefinitionResponse> ActivateAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var definition = await dbContext.WorkflowDefinitions
            .Include(x => x.DocumentType)
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (definition is null)
        {
            throw new DomainException(
                "WORKFLOW_DEFINITION_NOT_FOUND",
                $"Không tìm thấy định nghĩa quy trình với mã định danh '{id}'.");
        }

        if (definition.Steps.Count == 0)
        {
            throw new DomainException(
                "INVALID_WORKFLOW_STEPS",
                "Không thể kích hoạt quy trình chưa có bước phê duyệt nào.");
        }

        if (!definition.IsActive)
        {
            var now = DateTime.UtcNow;
            var documentTypeCode = definition.DocumentType?.Code ?? string.Empty;

            await using var transaction = dbContext.Database.IsRelational()
                ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
                : null;

            if (dbContext.Database.IsNpgsql())
            {
                await dbContext.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT id FROM document_types WHERE id = {definition.DocumentTypeId} FOR UPDATE",
                    cancellationToken);
            }

            var currentActives = await dbContext.WorkflowDefinitions
                .Where(x => x.DocumentTypeId == definition.DocumentTypeId && x.IsActive && x.Id != definition.Id)
                .ToListAsync(cancellationToken);

            foreach (var existing in currentActives)
            {
                existing.IsActive = false;
                existing.UpdatedAt = now;
            }

            if (currentActives.Count > 0)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            definition.IsActive = true;
            definition.UpdatedAt = now;

            auditLogService.AddEntry(new AuditLogEntryInput
            {
                EntityType = AuditActionConstants.EntityTypes.WorkflowDefinition,
                EntityId = definition.Id,
                EntityCode = $"{documentTypeCode}-v{definition.Version}",
                Action = AuditActionConstants.Actions.Activate,
                PreviousStatus = "Inactive",
                NewStatus = "Active",
                NewValues = new
                {
                    documentTypeCode,
                    definition.Id,
                    definition.Name,
                    definition.Version,
                    deactivatedIds = currentActives.Select(x => x.Id).ToList()
                },
                Note = $"Kích hoạt quy trình '{definition.Name}' (v{definition.Version}) làm quy trình áp dụng cho {documentTypeCode}."
            });

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                throw new DomainException(
                    "CONCURRENCY_CONFLICT",
                    "Trạng thái kích hoạt quy trình vừa bị thay đổi đồng thời. Vui lòng thử lại.");
            }

            logger.LogInformation(
                "Activated workflow definition {Name} v{Version} ({Id}) for {DocumentTypeCode} by {Actor}",
                definition.Name,
                definition.Version,
                definition.Id,
                documentTypeCode,
                currentUserService.ActorDisplay);
        }

        return await GetByIdAsync(definition.Id, cancellationToken);
    }

    private async Task<List<NormalizedStep>> ValidateAndNormalizeStepsAsync(
        IReadOnlyList<WorkflowStepDefinitionInput>? steps,
        CancellationToken cancellationToken)
    {
        if (steps is null || steps.Count == 0)
        {
            throw new DomainException(
                "INVALID_WORKFLOW_STEPS",
                "Quy trình phê duyệt phải có ít nhất 1 bước xử lý.");
        }

        var ordered = steps.OrderBy(x => x.StepOrder).ToList();
        var normalized = new List<NormalizedStep>(ordered.Count);

        for (var i = 0; i < ordered.Count; i++)
        {
            var step = ordered[i];
            var expectedOrder = i + 1;
            if (step.StepOrder != expectedOrder)
            {
                throw new DomainException(
                    "INVALID_WORKFLOW_STEPS",
                    "Thứ tự các bước phê duyệt (stepOrder) phải liên tiếp từ 1 đến N và không được trùng lặp.");
            }

            var stepName = (step.StepName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(stepName) || stepName.Length > 150)
            {
                throw new DomainException(
                    "INVALID_WORKFLOW_STEPS",
                    $"Tên bước ở vị trí thứ {step.StepOrder} không được để trống và tối đa 150 ký tự.");
            }

            if (!RoleConstants.IsValid(step.RequiredRole))
            {
                throw new DomainException(
                    "INVALID_WORKFLOW_STEPS",
                    $"Vai trò yêu cầu '{step.RequiredRole}' ở bước {step.StepOrder} không hợp lệ.");
            }

            normalized.Add(new NormalizedStep(
                step.StepOrder,
                stepName,
                RoleConstants.Normalize(step.RequiredRole),
                step.DefaultAssigneeUserId,
                step.AllowReassign));
        }

        var assigneeIds = normalized
            .Where(s => s.DefaultAssigneeUserId.HasValue)
            .Select(s => s.DefaultAssigneeUserId!.Value)
            .Distinct()
            .ToList();

        if (assigneeIds.Count > 0)
        {
            var usersById = await dbContext.Users
                .AsNoTracking()
                .Where(u => assigneeIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, cancellationToken);

            foreach (var step in normalized.Where(s => s.DefaultAssigneeUserId.HasValue))
            {
                var userId = step.DefaultAssigneeUserId!.Value;
                if (!usersById.TryGetValue(userId, out var user))
                {
                    throw new DomainException(
                        "INVALID_STEP_ASSIGNEE",
                        $"Không tìm thấy người phê duyệt mặc định cho bước {step.StepOrder} ({step.StepName}).");
                }

                if (!string.Equals(user.Status, User.ActiveStatus, StringComparison.OrdinalIgnoreCase))
                {
                    throw new DomainException(
                        "INVALID_STEP_ASSIGNEE",
                        $"Tài khoản '{user.ActorDisplay}' ở bước {step.StepOrder} ({step.StepName}) đang bị khóa, không thể chọn làm người duyệt mặc định.");
                }

                if (!string.Equals(user.Role, step.RequiredRole, StringComparison.OrdinalIgnoreCase))
                {
                    throw new DomainException(
                        "INVALID_STEP_ASSIGNEE",
                        $"Tài khoản '{user.ActorDisplay}' có vai trò '{user.Role}', không khớp vai trò yêu cầu '{step.RequiredRole}' ở bước {step.StepOrder} ({step.StepName}).");
                }
            }
        }

        return normalized;
    }

    private static void ValidateHeaderFields(
        string? rawName,
        string? rawDescription,
        out string name,
        out string? description)
    {
        var errors = new Dictionary<string, string[]>();

        name = (rawName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            errors["name"] = ["Tên quy trình phê duyệt không được để trống."];
        }
        else if (name.Length > 150)
        {
            errors["name"] = ["Tên quy trình phê duyệt không được vượt quá 150 ký tự."];
        }

        description = string.IsNullOrWhiteSpace(rawDescription) ? null : rawDescription.Trim();
        if (description is not null && description.Length > 500)
        {
            errors["description"] = ["Mô tả quy trình phê duyệt không được vượt quá 500 ký tự."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors);
        }
    }

    private static object CreateSnapshot(WorkflowDefinition definition, string documentTypeCode) => new
    {
        documentTypeCode,
        definition.Name,
        definition.Version,
        definition.IsActive,
        definition.Description,
        steps = definition.Steps
            .OrderBy(s => s.StepOrder)
            .Select(s => new
            {
                s.StepOrder,
                s.StepName,
                s.RequiredRole,
                s.DefaultAssigneeUserId,
                s.AllowReassign
            })
            .ToList()
    };

    private static WorkflowDefinitionResponse MapToResponse(WorkflowDefinition definition) => new()
    {
        Id = definition.Id,
        DocumentTypeId = definition.DocumentTypeId,
        DocumentTypeCode = definition.DocumentType?.Code ?? string.Empty,
        DocumentTypeName = definition.DocumentType?.Name ?? string.Empty,
        Name = definition.Name,
        Version = definition.Version,
        IsActive = definition.IsActive,
        Description = definition.Description,
        CreatedBy = definition.CreatedBy,
        CreatedAt = definition.CreatedAt,
        UpdatedAt = definition.UpdatedAt,
        Steps = definition.Steps
            .OrderBy(s => s.StepOrder)
            .Select(s => new WorkflowStepDefinitionResponse
            {
                Id = s.Id,
                StepOrder = s.StepOrder,
                StepName = s.StepName,
                RequiredRole = s.RequiredRole,
                DefaultAssigneeUserId = s.DefaultAssigneeUserId,
                DefaultAssigneeEmployeeCode = s.DefaultAssigneeUser?.EmployeeCode,
                DefaultAssigneeName = s.DefaultAssigneeUser?.ActorDisplay,
                AllowReassign = s.AllowReassign
            })
            .ToList()
    };

    private sealed record NormalizedStep(
        int StepOrder,
        string StepName,
        string RequiredRole,
        Guid? DefaultAssigneeUserId,
        bool AllowReassign);
}
