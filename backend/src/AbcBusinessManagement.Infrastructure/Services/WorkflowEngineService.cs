using System.Text;
using AbcBusinessManagement.Application.Common.Exceptions;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Outbox;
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

public sealed class WorkflowEngineService(
    ApplicationDbContext dbContext,
    IEnumerable<IDocumentApprovalHandler> documentHandlers,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    IOutboxService outboxService,
    IDateTimeProvider dateTimeProvider,
    ILogger<WorkflowEngineService> logger) : IWorkflowEngineService
{
    private const int MinDecisionCommentLength = 5;
    private const int MaxDecisionCommentLength = 1000;
    private const int MaxIdempotencyKeyLength = 100;

    public async Task<SubmitWorkflowResult> SubmitDocumentAsync(
        SubmitDocumentWorkflowInput input,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = RequireCurrentUserId();
        var normalizedTypeCode = NormalizeDocumentTypeCode(input.DocumentTypeCode);
        var idempotencyKey = NormalizeIdempotencyKey(input.IdempotencyKey);

        var documentType = await dbContext.DocumentTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code == normalizedTypeCode && x.IsActive, cancellationToken);

        if (documentType is null)
        {
            throw new DomainException(
                "DOCUMENT_TYPE_NOT_FOUND",
                $"Không tìm thấy loại hồ sơ '{normalizedTypeCode}' hoặc loại hồ sơ đang ngưng sử dụng.");
        }

        if (!documentType.RequiresApproval)
        {
            throw new DomainException(
                "WORKFLOW_NOT_REQUIRED",
                $"Loại hồ sơ '{documentType.Name}' không áp dụng quy trình phê duyệt.");
        }

        var handler = ResolveHandler(normalizedTypeCode);

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            var lockKey = ComputeAdvisoryLockKey($"{normalizedTypeCode}:{input.DocumentId:N}");
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({lockKey})",
                cancellationToken);
        }

        if (idempotencyKey is not null)
        {
            var existingByKey = await dbContext.WorkflowInstances
                .AsNoTracking()
                .Include(x => x.Steps)
                .FirstOrDefaultAsync(
                    x => x.DocumentTypeCode == normalizedTypeCode &&
                         x.DocumentId == input.DocumentId &&
                         x.IdempotencyKey == idempotencyKey,
                    cancellationToken);

            if (existingByKey is not null)
            {
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }

                var currentStatus = await handler.GetCurrentStatusAsync(input.DocumentId, cancellationToken)
                    ?? existingByKey.Status;

                return new SubmitWorkflowResult
                {
                    DocumentId = existingByKey.DocumentId,
                    DocumentCode = existingByKey.DocumentCode,
                    DocumentStatus = currentStatus,
                    IsIdempotentReplay = true,
                    WorkflowInstance = MapInstance(existingByKey, currentUserId)
                };
            }
        }

        var hasActiveInstance = await dbContext.WorkflowInstances
            .AsNoTracking()
            .AnyAsync(
                x => x.DocumentTypeCode == normalizedTypeCode &&
                     x.DocumentId == input.DocumentId &&
                     x.Status == WorkflowInstanceStatuses.InProgress,
                cancellationToken);

        if (hasActiveInstance)
        {
            throw new DomainException(
                "WORKFLOW_ALREADY_IN_PROGRESS",
                "Hồ sơ đang có một phiên phê duyệt đang xử lý. Không thể gửi duyệt trùng lặp.");
        }

        var snapshot = await handler.ValidateForSubmitAsync(input.DocumentId, cancellationToken);

        var activeDefinition = await dbContext.WorkflowDefinitions
            .AsNoTracking()
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(
                x => x.DocumentTypeId == documentType.Id && x.IsActive,
                cancellationToken);

        if (activeDefinition is null || activeDefinition.Steps.Count == 0)
        {
            throw new DomainException(
                "WORKFLOW_DEFINITION_NOT_FOUND",
                $"Loại hồ sơ '{documentType.Name}' chưa có quy trình phê duyệt nào đang kích hoạt.");
        }

        var orderedStepDefs = activeDefinition.Steps
            .OrderBy(x => x.StepOrder)
            .ToList();

        var resolvedAssignees = await ResolveStepAssigneesAsync(
            orderedStepDefs,
            input.StepAssignees,
            cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var instance = new WorkflowInstance
        {
            Id = Guid.NewGuid(),
            DocumentTypeCode = normalizedTypeCode,
            DocumentId = snapshot.DocumentId,
            DocumentCode = snapshot.DocumentCode,
            DocumentTitle = snapshot.DocumentTitle,
            WorkflowDefinitionId = activeDefinition.Id,
            WorkflowDefinitionVersion = activeDefinition.Version,
            Status = WorkflowInstanceStatuses.InProgress,
            CurrentStepOrder = orderedStepDefs[0].StepOrder,
            SubmittedByUserId = currentUserId,
            SubmittedByName = currentUserService.ActorDisplay,
            SubmittedAt = now,
            CompletedAt = null,
            IdempotencyKey = idempotencyKey,
            Version = 1
        };

        for (var i = 0; i < orderedStepDefs.Count; i++)
        {
            var stepDef = orderedStepDefs[i];
            var assignee = resolvedAssignees[stepDef.StepOrder];

            instance.Steps.Add(new WorkflowStepInstance
            {
                Id = Guid.NewGuid(),
                WorkflowInstanceId = instance.Id,
                StepOrder = stepDef.StepOrder,
                StepName = stepDef.StepName,
                RequiredRole = stepDef.RequiredRole,
                AssigneeUserId = assignee.Id,
                AssigneeName = assignee.ActorDisplay,
                Status = i == 0 ? WorkflowStepStatuses.InProgress : WorkflowStepStatuses.Pending,
                Version = 1
            });
        }

        dbContext.WorkflowInstances.Add(instance);

        var transition = await handler.OnWorkflowSubmittedAsync(
            snapshot.DocumentId,
            instance.Id,
            cancellationToken);

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = transition.AuditEntityType,
            EntityId = snapshot.DocumentId,
            EntityCode = snapshot.DocumentCode,
            Action = AuditActionConstants.Actions.Submit,
            PreviousStatus = transition.PreviousStatus,
            NewStatus = transition.NewStatus,
            NewValues = new
            {
                workflowInstanceId = instance.Id,
                workflowDefinitionId = activeDefinition.Id,
                workflowDefinitionName = activeDefinition.Name,
                workflowDefinitionVersion = activeDefinition.Version,
                documentTypeCode = normalizedTypeCode,
                currentStepOrder = instance.CurrentStepOrder,
                steps = instance.Steps
                    .OrderBy(s => s.StepOrder)
                    .Select(s => new
                    {
                        s.StepOrder,
                        s.StepName,
                        s.RequiredRole,
                        s.AssigneeUserId,
                        s.AssigneeName,
                        s.Status
                    })
                    .ToList()
            },
            Note = string.IsNullOrWhiteSpace(input.Note)
                ? $"Gửi duyệt hồ sơ {snapshot.DocumentCode} theo quy trình {activeDefinition.Name} (v{activeDefinition.Version})."
                : input.Note.Trim()
        });

        var firstStep = instance.Steps.OrderBy(s => s.StepOrder).First();
        outboxService.Enqueue(new OutboxEventInput
        {
            EventType = OutboxEventTypes.WorkflowSubmitted,
            AggregateType = OutboxAggregateTypes.WorkflowInstance,
            AggregateId = instance.Id,
            IdempotencyKey = $"wf-submit:{instance.Id:N}",
            Payload = new WorkflowOutboxPayload
            {
                WorkflowInstanceId = instance.Id,
                StepInstanceId = firstStep.Id,
                DocumentTypeCode = normalizedTypeCode,
                DocumentId = snapshot.DocumentId,
                DocumentCode = snapshot.DocumentCode,
                DocumentTitle = snapshot.DocumentTitle,
                StepOrder = firstStep.StepOrder,
                TotalSteps = orderedStepDefs.Count,
                StepName = firstStep.StepName,
                SubmittedByUserId = currentUserId,
                SubmittedByName = currentUserService.ActorDisplay,
                ActedByUserId = currentUserId,
                ActedByName = currentUserService.ActorDisplay,
                NextAssigneeUserId = firstStep.AssigneeUserId,
                NextAssigneeName = firstStep.AssigneeName,
                NextStepOrder = firstStep.StepOrder,
                NextStepName = firstStep.StepName,
                Comment = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim()
            }
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (TryGetUniqueConstraintName(ex, out var constraintName))
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            if (string.Equals(constraintName, "ux_workflow_instances_idempotency", StringComparison.OrdinalIgnoreCase) &&
                idempotencyKey is not null)
            {
                dbContext.ChangeTracker.Clear();
                var replayed = await dbContext.WorkflowInstances
                    .AsNoTracking()
                    .Include(x => x.Steps)
                    .FirstOrDefaultAsync(
                        x => x.DocumentTypeCode == normalizedTypeCode &&
                             x.DocumentId == input.DocumentId &&
                             x.IdempotencyKey == idempotencyKey,
                        cancellationToken);

                if (replayed is not null)
                {
                    var currentStatus = await handler.GetCurrentStatusAsync(input.DocumentId, cancellationToken)
                        ?? replayed.Status;

                    return new SubmitWorkflowResult
                    {
                        DocumentId = replayed.DocumentId,
                        DocumentCode = replayed.DocumentCode,
                        DocumentStatus = currentStatus,
                        IsIdempotentReplay = true,
                        WorkflowInstance = MapInstance(replayed, currentUserId)
                    };
                }
            }

            if (string.Equals(constraintName, "ux_workflow_instances_active_document", StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException(
                    "WORKFLOW_ALREADY_IN_PROGRESS",
                    "Hồ sơ đang có một phiên phê duyệt đang xử lý. Không thể gửi duyệt trùng lặp.");
            }

            throw;
        }

        logger.LogInformation(
            "Submitted {DocumentTypeCode} {DocumentCode} ({DocumentId}) into workflow instance {InstanceId} (v{Version}) by {Actor}",
            normalizedTypeCode,
            snapshot.DocumentCode,
            snapshot.DocumentId,
            instance.Id,
            activeDefinition.Version,
            currentUserService.ActorDisplay);

        return new SubmitWorkflowResult
        {
            DocumentId = snapshot.DocumentId,
            DocumentCode = snapshot.DocumentCode,
            DocumentStatus = transition.NewStatus,
            IsIdempotentReplay = false,
            WorkflowInstance = MapInstance(instance, currentUserId)
        };
    }

    public async Task<PagedResult<PendingApprovalItemResponse>> GetPendingApprovalsAsync(
        PendingApprovalQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var currentUserId = RequireCurrentUserId();

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => query.PageSize
        };

        var stepsQuery = dbContext.WorkflowStepInstances
            .AsNoTracking()
            .Where(s =>
                s.AssigneeUserId == currentUserId &&
                s.Status == WorkflowStepStatuses.InProgress &&
                s.WorkflowInstance != null &&
                s.WorkflowInstance.Status == WorkflowInstanceStatuses.InProgress &&
                s.StepOrder == s.WorkflowInstance.CurrentStepOrder);

        if (!string.IsNullOrWhiteSpace(query.DocumentTypeCode))
        {
            var normalizedTypeCode = query.DocumentTypeCode.Trim().ToUpperInvariant();
            stepsQuery = stepsQuery.Where(s => s.WorkflowInstance!.DocumentTypeCode == normalizedTypeCode);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            stepsQuery = stepsQuery.Where(s =>
                EF.Functions.ILike(s.WorkflowInstance!.DocumentCode, pattern) ||
                EF.Functions.ILike(s.WorkflowInstance!.DocumentTitle, pattern) ||
                EF.Functions.ILike(s.StepName, pattern) ||
                EF.Functions.ILike(s.WorkflowInstance!.SubmittedByName, pattern));
        }

        var totalItems = await stepsQuery.CountAsync(cancellationToken);

        var rawItems = await stepsQuery
            .OrderByDescending(s => s.WorkflowInstance!.SubmittedAt)
            .ThenBy(s => s.WorkflowInstance!.DocumentCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new
            {
                s.WorkflowInstanceId,
                StepInstanceId = s.Id,
                s.StepOrder,
                TotalSteps = s.WorkflowInstance!.Steps.Count,
                s.StepName,
                s.RequiredRole,
                s.WorkflowInstance!.DocumentTypeCode,
                s.WorkflowInstance!.DocumentId,
                s.WorkflowInstance!.DocumentCode,
                s.WorkflowInstance!.DocumentTitle,
                s.WorkflowInstance!.SubmittedByName,
                s.WorkflowInstance!.SubmittedAt,
                InstanceVersion = s.WorkflowInstance!.Version,
                StepVersion = s.Version
            })
            .ToListAsync(cancellationToken);

        var metadataByKey = new Dictionary<(string TypeCode, Guid DocId), PendingDocumentMetadata>();
        foreach (var group in rawItems.GroupBy(x => x.DocumentTypeCode, StringComparer.OrdinalIgnoreCase))
        {
            var groupHandler = documentHandlers.FirstOrDefault(
                h => string.Equals(h.DocumentTypeCode, group.Key, StringComparison.OrdinalIgnoreCase));

            if (groupHandler is null)
            {
                continue;
            }

            var docIds = group.Select(x => x.DocumentId).Distinct().ToList();
            var groupMeta = await groupHandler.GetPendingMetadataAsync(docIds, cancellationToken);
            foreach (var kv in groupMeta)
            {
                metadataByKey[(group.Key.ToUpperInvariant(), kv.Key)] = kv.Value;
            }
        }

        var items = rawItems
            .Select(x =>
            {
                metadataByKey.TryGetValue((x.DocumentTypeCode.ToUpperInvariant(), x.DocumentId), out var docMeta);
                return new PendingApprovalItemResponse
                {
                    WorkflowInstanceId = x.WorkflowInstanceId,
                    StepInstanceId = x.StepInstanceId,
                    StepOrder = x.StepOrder,
                    TotalSteps = x.TotalSteps,
                    StepName = x.StepName,
                    RequiredRole = x.RequiredRole,
                    DocumentTypeCode = x.DocumentTypeCode,
                    DocumentId = x.DocumentId,
                    DocumentCode = x.DocumentCode,
                    DocumentTitle = x.DocumentTitle,
                    CustomerName = docMeta?.CustomerName,
                    ContractValue = docMeta?.DocumentValue,
                    ValueSummaryLabel = docMeta?.ValueSummaryLabel,
                    SubmittedByName = x.SubmittedByName,
                    SubmittedAt = x.SubmittedAt,
                    InstanceVersion = x.InstanceVersion,
                    StepVersion = x.StepVersion
                };
            })
            .ToList();

        return new PagedResult<PendingApprovalItemResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    public async Task<WorkflowInstanceResponse> GetInstanceByIdAsync(
        Guid instanceId,
        CancellationToken cancellationToken = default)
    {
        var instance = await dbContext.WorkflowInstances
            .AsNoTracking()
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(x => x.Id == instanceId, cancellationToken);

        if (instance is null)
        {
            throw new DomainException(
                "WORKFLOW_INSTANCE_NOT_FOUND",
                $"Không tìm thấy phiên phê duyệt với mã định danh '{instanceId}'.");
        }

        return MapInstance(instance, currentUserService.UserId);
    }

    public async Task<IReadOnlyList<WorkflowInstanceResponse>> GetInstancesByDocumentAsync(
        string documentTypeCode,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var normalizedTypeCode = NormalizeDocumentTypeCode(documentTypeCode);

        var instances = await dbContext.WorkflowInstances
            .AsNoTracking()
            .Include(x => x.Steps)
            .Where(x => x.DocumentTypeCode == normalizedTypeCode && x.DocumentId == documentId)
            .OrderByDescending(x => x.SubmittedAt)
            .ToListAsync(cancellationToken);

        var currentUserId = currentUserService.UserId;
        return instances.Select(x => MapInstance(x, currentUserId)).ToList();
    }

    public async Task<DocumentApprovalProgressResponse> GetDocumentProgressAsync(
        string documentTypeCode,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var normalizedTypeCode = NormalizeDocumentTypeCode(documentTypeCode);

        var documentTypeExists = await dbContext.DocumentTypes
            .AsNoTracking()
            .AnyAsync(x => x.Code == normalizedTypeCode, cancellationToken);

        if (!documentTypeExists)
        {
            throw new DomainException(
                "DOCUMENT_TYPE_NOT_FOUND",
                $"Không tìm thấy loại hồ sơ '{normalizedTypeCode}'.");
        }

        var handler = ResolveHandler(normalizedTypeCode);
        var header = await handler.GetProgressHeaderAsync(documentId, cancellationToken);
        if (header is null)
        {
            if (string.Equals(normalizedTypeCode, DocumentTypeCodes.Contract, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException(
                    "CONTRACT_NOT_FOUND",
                    $"Không tìm thấy hợp đồng với mã định danh '{documentId}'.");
            }

            throw new DomainException(
                "DOCUMENT_NOT_FOUND",
                $"Không tìm thấy hồ sơ '{documentId}' thuộc loại '{normalizedTypeCode}'.");
        }

        var instancesChronological = await dbContext.WorkflowInstances
            .AsNoTracking()
            .Include(x => x.Steps)
            .Where(x => x.DocumentTypeCode == normalizedTypeCode && x.DocumentId == documentId)
            .OrderBy(x => x.SubmittedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        if (instancesChronological.Count == 0)
        {
            return new DocumentApprovalProgressResponse
            {
                DocumentTypeCode = normalizedTypeCode,
                DocumentId = header.DocumentId,
                DocumentCode = header.DocumentCode,
                DocumentTitle = header.DocumentTitle,
                DocumentStatus = header.DocumentStatus,
                HasWorkflow = false,
                TotalRounds = 0,
                ActiveRound = null,
                CompletedSteps = [],
                CurrentStep = null,
                RemainingSteps = [],
                Rounds = []
            };
        }

        var currentUserId = currentUserService.UserId;
        var roundsChronological = instancesChronological
            .Select((instance, index) => MapProgressRound(instance, index + 1, currentUserId))
            .ToList();

        var roundsNewestFirst = roundsChronological
            .OrderByDescending(r => r.RoundNumber)
            .ToList();

        var primaryRound = roundsNewestFirst.FirstOrDefault(r =>
            string.Equals(r.Status, WorkflowInstanceStatuses.InProgress, StringComparison.OrdinalIgnoreCase))
            ?? roundsNewestFirst[0];

        var completedSteps = primaryRound.Steps
            .Where(s =>
                string.Equals(s.Status, WorkflowStepStatuses.Approved, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.Status, WorkflowStepStatuses.Rejected, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.Status, WorkflowStepStatuses.RevisionRequested, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var currentStep = primaryRound.Steps.FirstOrDefault(s =>
            string.Equals(primaryRound.Status, WorkflowInstanceStatuses.InProgress, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(s.Status, WorkflowStepStatuses.InProgress, StringComparison.OrdinalIgnoreCase) &&
            s.StepOrder == primaryRound.CurrentStepOrder);

        var remainingSteps = primaryRound.Steps
            .Where(s =>
                (currentStep is null || s.StepInstanceId != currentStep.StepInstanceId) &&
                !completedSteps.Any(c => c.StepInstanceId == s.StepInstanceId))
            .ToList();

        return new DocumentApprovalProgressResponse
        {
            DocumentTypeCode = normalizedTypeCode,
            DocumentId = header.DocumentId,
            DocumentCode = header.DocumentCode,
            DocumentTitle = header.DocumentTitle,
            DocumentStatus = header.DocumentStatus,
            HasWorkflow = true,
            TotalRounds = roundsNewestFirst.Count,
            ActiveRound = new ApprovalRoundSummaryResponse
            {
                RoundNumber = primaryRound.RoundNumber,
                WorkflowInstanceId = primaryRound.WorkflowInstanceId,
                WorkflowDefinitionVersion = primaryRound.WorkflowDefinitionVersion,
                InstanceVersion = primaryRound.InstanceVersion,
                Status = primaryRound.Status,
                CurrentStepOrder = primaryRound.CurrentStepOrder,
                TotalSteps = primaryRound.TotalSteps,
                SubmittedByName = primaryRound.SubmittedByName,
                SubmittedAt = primaryRound.SubmittedAt,
                CompletedAt = primaryRound.CompletedAt
            },
            CompletedSteps = completedSteps,
            CurrentStep = currentStep,
            RemainingSteps = remainingSteps,
            Rounds = roundsNewestFirst
        };
    }

    public Task<ApprovalActionResultResponse> ApproveStepAsync(
        Guid instanceId,
        Guid stepInstanceId,
        ApprovalDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        ProcessDecisionAsync(
            instanceId,
            stepInstanceId,
            WorkflowDecisions.Approve,
            request,
            cancellationToken);

    public Task<ApprovalActionResultResponse> RejectStepAsync(
        Guid instanceId,
        Guid stepInstanceId,
        ApprovalDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        ProcessDecisionAsync(
            instanceId,
            stepInstanceId,
            WorkflowDecisions.Reject,
            request,
            cancellationToken);

    public Task<ApprovalActionResultResponse> RequestRevisionAsync(
        Guid instanceId,
        Guid stepInstanceId,
        ApprovalDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        ProcessDecisionAsync(
            instanceId,
            stepInstanceId,
            WorkflowDecisions.RequestRevision,
            request,
            cancellationToken);

    private async Task<ApprovalActionResultResponse> ProcessDecisionAsync(
        Guid instanceId,
        Guid stepInstanceId,
        string decision,
        ApprovalDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var currentUserId = RequireCurrentUserId();
        var actorDisplay = currentUserService.ActorDisplay;
        var trimmedComment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

        if (trimmedComment is not null && trimmedComment.Length > MaxDecisionCommentLength)
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["comment"] = [$"Nhận xét/lý do không được vượt quá {MaxDecisionCommentLength} ký tự."]
            });
        }

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM workflow_instances WHERE id = {instanceId} FOR UPDATE",
                cancellationToken);
        }

        var instance = await dbContext.WorkflowInstances
            .Include(x => x.Steps)
            .FirstOrDefaultAsync(x => x.Id == instanceId, cancellationToken);

        if (instance is null)
        {
            throw new DomainException(
                "WORKFLOW_INSTANCE_NOT_FOUND",
                $"Không tìm thấy phiên phê duyệt với mã định danh '{instanceId}'.");
        }

        var step = instance.Steps.FirstOrDefault(x => x.Id == stepInstanceId);
        if (step is null)
        {
            throw new DomainException(
                "WORKFLOW_INSTANCE_NOT_FOUND",
                $"Không tìm thấy bước phê duyệt '{stepInstanceId}' thuộc phiên '{instanceId}'.");
        }

        // Quy tắc APR-01: Kiểm tra đúng AssigneeUserId trước để không lộ trạng thái bước cho người không có quyền
        if (step.AssigneeUserId != currentUserId)
        {
            throw new DomainException(
                "APPROVAL_NOT_ASSIGNEE",
                $"Bạn không phải là người được phân công xử lý bước '{step.StepName}' (đang giao cho {step.AssigneeName}).");
        }

        // Kiểm tra Optimistic Concurrency theo version của WorkflowInstance (an toàn cho cả quy trình >= 3 bước)
        if (request.ExpectedVersion.HasValue && request.ExpectedVersion.Value != instance.Version)
        {
            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Phiên phê duyệt đã được cập nhật bởi thao tác khác. Vui lòng tải lại dữ liệu mới nhất.");
        }

        // Quy tắc APR-02: Bước phải đang InProgress và đúng lượt CurrentStepOrder
        if (!string.Equals(instance.Status, WorkflowInstanceStatuses.InProgress, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(step.Status, WorkflowStepStatuses.InProgress, StringComparison.OrdinalIgnoreCase) ||
            step.StepOrder != instance.CurrentStepOrder)
        {
            throw new DomainException(
                "APPROVAL_STEP_NOT_ACTIONABLE",
                "Bước phê duyệt này chưa đến lượt xử lý hoặc phiên quy trình đã kết thúc.");
        }

        // Quy tắc APR-03: Bắt buộc nhập lý do tối thiểu 5 ký tự khi Từ chối hoặc Yêu cầu chỉnh sửa
        if ((decision is WorkflowDecisions.Reject or WorkflowDecisions.RequestRevision) &&
            (string.IsNullOrWhiteSpace(trimmedComment) || trimmedComment.Length < MinDecisionCommentLength))
        {
            throw new DomainException(
                "COMMENT_REQUIRED",
                $"Vui lòng nhập lý do từ {MinDecisionCommentLength} ký tự trở lên khi từ chối hoặc yêu cầu chỉnh sửa.");
        }

        var handler = ResolveHandler(instance.DocumentTypeCode);
        var orderedSteps = instance.Steps.OrderBy(x => x.StepOrder).ToList();
        var now = dateTimeProvider.UtcNow;

        step.Decision = decision;
        step.Comment = trimmedComment;
        step.ActedByUserId = currentUserId;
        step.ActedByName = actorDisplay;
        step.ActedAt = now;
        step.Version += 1;

        DocumentStatusTransition transition;
        string auditAction;
        string auditNote;
        string outboxEventType;
        string outboxIdempotencyKey;
        WorkflowStepInstance? nextStepForOutbox = null;

        if (decision == WorkflowDecisions.Approve)
        {
            step.Status = WorkflowStepStatuses.Approved;
            var nextStep = orderedSteps.FirstOrDefault(s => s.StepOrder > step.StepOrder);

            if (nextStep is not null)
            {
                nextStepForOutbox = nextStep;
                nextStep.Status = WorkflowStepStatuses.InProgress;
                nextStep.Version += 1;
                instance.CurrentStepOrder = nextStep.StepOrder;
                instance.Version += 1;

                transition = await handler.OnWorkflowStepApprovedAsync(
                    instance.DocumentId,
                    instance.Id,
                    step.StepOrder,
                    nextStep.StepOrder,
                    cancellationToken);

                auditAction = AuditActionConstants.Actions.ApproveStep;
                auditNote = string.IsNullOrWhiteSpace(trimmedComment)
                    ? $"Phê duyệt bước {step.StepOrder} ({step.StepName}), chuyển tiếp sang bước {nextStep.StepOrder} ({nextStep.StepName})."
                    : trimmedComment;
                outboxEventType = OutboxEventTypes.WorkflowStepApproved;
                outboxIdempotencyKey = $"wf-step-approve:{step.Id:N}";
            }
            else
            {
                instance.Status = WorkflowInstanceStatuses.Approved;
                instance.CompletedAt = now;
                instance.Version += 1;

                transition = await handler.OnWorkflowApprovedAsync(
                    instance.DocumentId,
                    instance.Id,
                    cancellationToken);

                auditAction = AuditActionConstants.Actions.Approve;
                auditNote = string.IsNullOrWhiteSpace(trimmedComment)
                    ? $"Phê duyệt hoàn tất bước cuối ({step.StepOrder}/{orderedSteps.Count}: {step.StepName})."
                    : trimmedComment;
                outboxEventType = OutboxEventTypes.WorkflowApproved;
                outboxIdempotencyKey = $"wf-approve:{instance.Id:N}";
            }
        }
        else if (decision == WorkflowDecisions.Reject)
        {
            step.Status = WorkflowStepStatuses.Rejected;
            SkipRemainingPendingSteps(orderedSteps, step.StepOrder);

            instance.Status = WorkflowInstanceStatuses.Rejected;
            instance.CompletedAt = now;
            instance.Version += 1;

            transition = await handler.OnWorkflowRejectedAsync(
                instance.DocumentId,
                instance.Id,
                trimmedComment!,
                cancellationToken);

            auditAction = AuditActionConstants.Actions.Reject;
            auditNote = trimmedComment!;
            outboxEventType = OutboxEventTypes.WorkflowRejected;
            outboxIdempotencyKey = $"wf-reject:{step.Id:N}";
        }
        else
        {
            step.Status = WorkflowStepStatuses.RevisionRequested;
            SkipRemainingPendingSteps(orderedSteps, step.StepOrder);

            instance.Status = WorkflowInstanceStatuses.RevisionRequested;
            instance.CompletedAt = now;
            instance.Version += 1;

            transition = await handler.OnWorkflowRevisionRequestedAsync(
                instance.DocumentId,
                instance.Id,
                trimmedComment!,
                cancellationToken);

            auditAction = AuditActionConstants.Actions.RequestRevision;
            auditNote = trimmedComment!;
            outboxEventType = OutboxEventTypes.WorkflowRevisionRequested;
            outboxIdempotencyKey = $"wf-revise:{step.Id:N}";
        }

        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = transition.AuditEntityType,
            EntityId = instance.DocumentId,
            EntityCode = instance.DocumentCode,
            Action = auditAction,
            PreviousStatus = transition.PreviousStatus,
            NewStatus = transition.NewStatus,
            NewValues = new
            {
                workflowInstanceId = instance.Id,
                workflowInstanceStatus = instance.Status,
                stepInstanceId = step.Id,
                stepOrder = step.StepOrder,
                stepName = step.StepName,
                requiredRole = step.RequiredRole,
                decision,
                comment = trimmedComment,
                actedByUserId = currentUserId,
                actedByName = actorDisplay,
                actedAt = now,
                currentStepOrder = instance.CurrentStepOrder
            },
            Note = auditNote
        });

        outboxService.Enqueue(new OutboxEventInput
        {
            EventType = outboxEventType,
            AggregateType = OutboxAggregateTypes.WorkflowInstance,
            AggregateId = instance.Id,
            IdempotencyKey = outboxIdempotencyKey,
            Payload = new WorkflowOutboxPayload
            {
                WorkflowInstanceId = instance.Id,
                StepInstanceId = step.Id,
                DocumentTypeCode = instance.DocumentTypeCode,
                DocumentId = instance.DocumentId,
                DocumentCode = instance.DocumentCode,
                DocumentTitle = instance.DocumentTitle,
                StepOrder = step.StepOrder,
                TotalSteps = orderedSteps.Count,
                StepName = step.StepName,
                SubmittedByUserId = instance.SubmittedByUserId,
                SubmittedByName = instance.SubmittedByName,
                ActedByUserId = currentUserId,
                ActedByName = actorDisplay,
                NextAssigneeUserId = nextStepForOutbox?.AssigneeUserId,
                NextAssigneeName = nextStepForOutbox?.AssigneeName,
                NextStepOrder = nextStepForOutbox?.StepOrder,
                NextStepName = nextStepForOutbox?.StepName,
                Comment = trimmedComment
            }
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == "23P01")
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException(
                "PRICE_LIST_OVERLAP_CONFLICT",
                "Khoảng thời gian hiệu lực của bảng giá bị chồng lấn với một bảng giá đang hiệu lực khác cùng phạm vi và nhóm dịch vụ.");
        }
        catch (DbUpdateConcurrencyException)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw new DomainException(
                "CONCURRENCY_CONFLICT",
                "Phiên phê duyệt vừa bị thay đổi đồng thời. Vui lòng tải lại trang và thử lại.");
        }

        logger.LogInformation(
            "Processed {Decision} on workflow instance {InstanceId} step {StepOrder} ({StepName}) for {DocumentCode} by {Actor}; document status {PreviousStatus} -> {NewStatus}",
            decision,
            instance.Id,
            step.StepOrder,
            step.StepName,
            instance.DocumentCode,
            actorDisplay,
            transition.PreviousStatus,
            transition.NewStatus);

        return new ApprovalActionResultResponse
        {
            DocumentStatus = transition.NewStatus,
            WorkflowInstance = MapInstance(instance, currentUserId)
        };
    }

    private async Task<Dictionary<int, User>> ResolveStepAssigneesAsync(
        IReadOnlyList<WorkflowStepDefinition> orderedStepDefs,
        IReadOnlyList<StepAssigneeOverrideInput>? overrides,
        CancellationToken cancellationToken)
    {
        var overrideMap = new Dictionary<int, Guid>();
        if (overrides is not null)
        {
            foreach (var item in overrides)
            {
                if (!overrideMap.TryAdd(item.StepOrder, item.AssigneeUserId))
                {
                    throw new DomainException(
                        "INVALID_STEP_ASSIGNEE",
                        $"Danh sách phân công người duyệt chứa thứ tự bước '{item.StepOrder}' bị trùng lặp.");
                }
            }
        }

        var validStepOrders = orderedStepDefs.Select(x => x.StepOrder).ToHashSet();
        foreach (var stepOrder in overrideMap.Keys)
        {
            if (!validStepOrders.Contains(stepOrder))
            {
                throw new DomainException(
                    "INVALID_STEP_ASSIGNEE",
                    $"Thứ tự bước '{stepOrder}' không tồn tại trong quy trình phê duyệt đang kích hoạt.");
            }
        }

        var desiredUserByStep = new Dictionary<int, Guid>(orderedStepDefs.Count);
        foreach (var stepDef in orderedStepDefs)
        {
            if (overrideMap.TryGetValue(stepDef.StepOrder, out var overrideUserId))
            {
                if (!stepDef.AllowReassign &&
                    stepDef.DefaultAssigneeUserId.HasValue &&
                    overrideUserId != stepDef.DefaultAssigneeUserId.Value)
                {
                    throw new DomainException(
                        "INVALID_STEP_ASSIGNEE",
                        $"Bước {stepDef.StepOrder} ({stepDef.StepName}) không cho phép thay đổi người duyệt mặc định.");
                }

                desiredUserByStep[stepDef.StepOrder] = overrideUserId;
            }
            else if (stepDef.DefaultAssigneeUserId.HasValue)
            {
                desiredUserByStep[stepDef.StepOrder] = stepDef.DefaultAssigneeUserId.Value;
            }
            else
            {
                throw new DomainException(
                    "INVALID_STEP_ASSIGNEE",
                    $"Bước {stepDef.StepOrder} ({stepDef.StepName}) chưa được chỉ định người phê duyệt.");
            }
        }

        var userIds = desiredUserByStep.Values.Distinct().ToList();
        var usersById = await dbContext.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        var result = new Dictionary<int, User>(orderedStepDefs.Count);
        foreach (var stepDef in orderedStepDefs)
        {
            var assigneeId = desiredUserByStep[stepDef.StepOrder];
            if (!usersById.TryGetValue(assigneeId, out var user))
            {
                throw new DomainException(
                    "INVALID_STEP_ASSIGNEE",
                    $"Không tìm thấy tài khoản người phê duyệt được chỉ định ở bước {stepDef.StepOrder} ({stepDef.StepName}).");
            }

            if (!string.Equals(user.Status, User.ActiveStatus, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException(
                    "INVALID_STEP_ASSIGNEE",
                    $"Tài khoản '{user.ActorDisplay}' ở bước {stepDef.StepOrder} ({stepDef.StepName}) đang bị khóa, không thể giao phê duyệt.");
            }

            if (!string.Equals(user.Role, stepDef.RequiredRole, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException(
                    "INVALID_STEP_ASSIGNEE",
                    $"Tài khoản '{user.ActorDisplay}' có vai trò '{user.Role}', không khớp vai trò yêu cầu '{stepDef.RequiredRole}' của bước {stepDef.StepOrder} ({stepDef.StepName}).");
            }

            result[stepDef.StepOrder] = user;
        }

        return result;
    }

    private IDocumentApprovalHandler ResolveHandler(string normalizedTypeCode)
    {
        var handler = documentHandlers.FirstOrDefault(x =>
            string.Equals(x.DocumentTypeCode, normalizedTypeCode, StringComparison.OrdinalIgnoreCase));

        if (handler is null)
        {
            throw new DomainException(
                "WORKFLOW_DEFINITION_NOT_FOUND",
                $"Loại hồ sơ '{normalizedTypeCode}' chưa được cấu hình trình xử lý phê duyệt trong hệ thống.");
        }

        return handler;
    }

    private Guid RequireCurrentUserId()
    {
        if (!currentUserService.UserId.HasValue || currentUserService.UserId.Value == Guid.Empty)
        {
            throw new DomainException(
                "UNAUTHORIZED",
                "Không xác định được tài khoản đang đăng nhập.");
        }

        return currentUserService.UserId.Value;
    }

    private static string NormalizeDocumentTypeCode(string? documentTypeCode)
    {
        if (string.IsNullOrWhiteSpace(documentTypeCode))
        {
            throw new DomainException(
                "DOCUMENT_TYPE_NOT_FOUND",
                "Mã loại hồ sơ không được để trống.");
        }

        return documentTypeCode.Trim().ToUpperInvariant();
    }

    private static string? NormalizeIdempotencyKey(string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return null;
        }

        var trimmed = idempotencyKey.Trim();
        if (trimmed.Length > MaxIdempotencyKeyLength)
        {
            throw new RequestValidationException(new Dictionary<string, string[]>
            {
                ["idempotencyKey"] = [$"Khóa chống gửi trùng (Idempotency-Key) không được vượt quá {MaxIdempotencyKeyLength} ký tự."]
            });
        }

        return trimmed;
    }

    private static void SkipRemainingPendingSteps(
        IReadOnlyList<WorkflowStepInstance> orderedSteps,
        int actedStepOrder)
    {
        foreach (var pendingStep in orderedSteps.Where(s =>
                     s.StepOrder > actedStepOrder &&
                     string.Equals(s.Status, WorkflowStepStatuses.Pending, StringComparison.OrdinalIgnoreCase)))
        {
            pendingStep.Status = WorkflowStepStatuses.Skipped;
            pendingStep.Version += 1;
        }
    }

    private static WorkflowInstanceResponse MapInstance(
        WorkflowInstance instance,
        Guid? currentUserId)
    {
        var isInstanceInProgress = string.Equals(
            instance.Status,
            WorkflowInstanceStatuses.InProgress,
            StringComparison.OrdinalIgnoreCase);

        var steps = instance.Steps
            .OrderBy(s => s.StepOrder)
            .Select(s => new WorkflowStepInstanceResponse
            {
                Id = s.Id,
                StepOrder = s.StepOrder,
                StepName = s.StepName,
                RequiredRole = s.RequiredRole,
                AssigneeUserId = s.AssigneeUserId,
                AssigneeName = s.AssigneeName,
                Status = s.Status,
                Decision = s.Decision,
                Comment = s.Comment,
                ActedByUserId = s.ActedByUserId,
                ActedByName = s.ActedByName,
                ActedAt = s.ActedAt,
                Version = s.Version,
                CanCurrentUserAct =
                    currentUserId.HasValue &&
                    isInstanceInProgress &&
                    s.StepOrder == instance.CurrentStepOrder &&
                    string.Equals(s.Status, WorkflowStepStatuses.InProgress, StringComparison.OrdinalIgnoreCase) &&
                    s.AssigneeUserId == currentUserId.Value
            })
            .ToList();

        return new WorkflowInstanceResponse
        {
            Id = instance.Id,
            DocumentTypeCode = instance.DocumentTypeCode,
            DocumentId = instance.DocumentId,
            DocumentCode = instance.DocumentCode,
            DocumentTitle = instance.DocumentTitle,
            WorkflowDefinitionId = instance.WorkflowDefinitionId,
            WorkflowDefinitionVersion = instance.WorkflowDefinitionVersion,
            Status = instance.Status,
            CurrentStepOrder = instance.CurrentStepOrder,
            SubmittedByUserId = instance.SubmittedByUserId,
            SubmittedByName = instance.SubmittedByName,
            SubmittedAt = instance.SubmittedAt,
            CompletedAt = instance.CompletedAt,
            Version = instance.Version,
            Steps = steps
        };
    }

    private static ApprovalRoundDetailResponse MapProgressRound(
        WorkflowInstance instance,
        int roundNumber,
        Guid? currentUserId)
    {
        var isInstanceInProgress = string.Equals(
            instance.Status,
            WorkflowInstanceStatuses.InProgress,
            StringComparison.OrdinalIgnoreCase);

        var steps = instance.Steps
            .OrderBy(s => s.StepOrder)
            .Select(s => new ApprovalProgressStepResponse
            {
                StepInstanceId = s.Id,
                StepOrder = s.StepOrder,
                StepName = s.StepName,
                RequiredRole = s.RequiredRole,
                AssigneeUserId = s.AssigneeUserId,
                AssigneeName = s.AssigneeName,
                Status = s.Status,
                Decision = s.Decision,
                Comment = s.Comment,
                ActedByName = s.ActedByName,
                ActedAt = s.ActedAt,
                CanCurrentUserAct =
                    currentUserId.HasValue &&
                    isInstanceInProgress &&
                    s.StepOrder == instance.CurrentStepOrder &&
                    string.Equals(s.Status, WorkflowStepStatuses.InProgress, StringComparison.OrdinalIgnoreCase) &&
                    s.AssigneeUserId == currentUserId.Value
            })
            .ToList();

        return new ApprovalRoundDetailResponse
        {
            RoundNumber = roundNumber,
            WorkflowInstanceId = instance.Id,
            WorkflowDefinitionVersion = instance.WorkflowDefinitionVersion,
            InstanceVersion = instance.Version,
            Status = instance.Status,
            CurrentStepOrder = instance.CurrentStepOrder,
            TotalSteps = steps.Count,
            SubmittedByName = instance.SubmittedByName,
            SubmittedAt = instance.SubmittedAt,
            CompletedAt = instance.CompletedAt,
            Steps = steps
        };
    }

    private static long ComputeAdvisoryLockKey(string value)
    {
        const ulong offsetBasis = 14695981039346656037UL;
        const ulong prime = 1099511628211UL;

        var hash = offsetBasis;
        foreach (var b in Encoding.UTF8.GetBytes(value))
        {
            hash ^= b;
            hash *= prime;
        }

        return unchecked((long)hash);
    }

    private static bool TryGetUniqueConstraintName(DbUpdateException exception, out string? constraintName)
    {
        if (exception.InnerException is PostgresException pgException &&
            pgException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            constraintName = pgException.ConstraintName;
            return true;
        }

        constraintName = null;
        return false;
    }
}
