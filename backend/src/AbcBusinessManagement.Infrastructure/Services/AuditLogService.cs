using System.Text.Json;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class AuditLogService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider) : IAuditLogService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly Dictionary<string, string> CanonicalEntityTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [AuditActionConstants.EntityTypes.Contract] = AuditActionConstants.EntityTypes.Contract,
        [AuditActionConstants.EntityTypes.Customer] = AuditActionConstants.EntityTypes.Customer,
        [AuditActionConstants.EntityTypes.User] = AuditActionConstants.EntityTypes.User,
        [AuditActionConstants.EntityTypes.Auth] = AuditActionConstants.EntityTypes.Auth,
        [AuditActionConstants.EntityTypes.DocumentType] = AuditActionConstants.EntityTypes.DocumentType,
        [AuditActionConstants.EntityTypes.WorkflowDefinition] = AuditActionConstants.EntityTypes.WorkflowDefinition,
        [AuditActionConstants.EntityTypes.WorkflowInstance] = AuditActionConstants.EntityTypes.WorkflowInstance,
        [AuditActionConstants.EntityTypes.OutboxEvent] = AuditActionConstants.EntityTypes.OutboxEvent,
        [AuditActionConstants.EntityTypes.Notification] = AuditActionConstants.EntityTypes.Notification
    };

    public void AddEntry(AuditLogEntryInput entry)
    {
        dbContext.AuditLogs.Add(BuildEntity(entry));
    }

    public async Task RecordStandaloneAsync(
        AuditLogEntryInput entry,
        CancellationToken cancellationToken = default)
    {
        dbContext.AuditLogs.Add(BuildEntity(entry));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<AuditLogResponse>> GetLogsAsync(
        AuditLogQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize
        };

        var logs = dbContext.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            var trimmed = query.EntityType.Trim();
            if (CanonicalEntityTypes.TryGetValue(trimmed, out var canonicalEntityType))
            {
                logs = logs.Where(x => x.EntityType == canonicalEntityType);
            }
            else
            {
                var upper = trimmed.ToUpperInvariant();
                logs = logs.Where(x => x.EntityType.ToUpper() == upper);
            }
        }

        if (query.EntityId.HasValue)
        {
            logs = logs.Where(x => x.EntityId == query.EntityId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var normalizedAction = query.Action.Trim().ToUpperInvariant();
            logs = logs.Where(x => x.Action == normalizedAction);
        }

        if (!string.IsNullOrWhiteSpace(query.Actor))
        {
            var pattern = $"%{query.Actor.Trim()}%";
            logs = logs.Where(x => EF.Functions.ILike(x.ActorName, pattern));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            logs = logs.Where(x =>
                EF.Functions.ILike(x.EntityCode, pattern) ||
                EF.Functions.ILike(x.ActorName, pattern) ||
                (x.Note != null && EF.Functions.ILike(x.Note, pattern)));
        }

        if (query.FromDate.HasValue)
        {
            var rawFrom = query.FromDate.Value;
            var fromUtc = rawFrom.Kind switch
            {
                DateTimeKind.Utc => rawFrom,
                DateTimeKind.Local => rawFrom.ToUniversalTime(),
                _ => rawFrom.TimeOfDay == TimeSpan.Zero
                    ? dateTimeProvider.StartOfVietnamDayUtc(DateOnly.FromDateTime(rawFrom))
                    : DateTime.SpecifyKind(rawFrom, DateTimeKind.Utc)
            };
            logs = logs.Where(x => x.OccurredAt >= fromUtc);
        }

        if (query.ToDate.HasValue)
        {
            var rawTo = query.ToDate.Value;
            var toUtc = rawTo.Kind switch
            {
                DateTimeKind.Utc => rawTo,
                DateTimeKind.Local => rawTo.ToUniversalTime(),
                _ => rawTo.TimeOfDay == TimeSpan.Zero
                    ? dateTimeProvider.EndOfVietnamDayUtc(DateOnly.FromDateTime(rawTo))
                    : DateTime.SpecifyKind(rawTo, DateTimeKind.Utc)
            };
            logs = logs.Where(x => x.OccurredAt <= toUtc);
        }

        var totalItems = await logs.CountAsync(cancellationToken);

        var items = await logs
            .OrderByDescending(x => x.OccurredAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AuditLogResponse
            {
                Id = x.Id,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                EntityCode = x.EntityCode,
                Action = x.Action,
                ActorId = x.ActorId,
                ActorName = x.ActorName,
                ActorRole = x.ActorRole,
                PreviousStatus = x.PreviousStatus,
                NewStatus = x.NewStatus,
                OldValuesJson = x.OldValuesJson,
                NewValuesJson = x.NewValuesJson,
                Note = x.Note,
                TraceId = x.TraceId,
                OccurredAt = x.OccurredAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems
        };
    }

    private AuditLog BuildEntity(AuditLogEntryInput entry)
    {
        var isSystemActor = string.Equals(
            entry.ActorRole,
            AuditActionConstants.SystemActors.BackgroundJobRole,
            StringComparison.OrdinalIgnoreCase);

        var actorId = isSystemActor ? entry.ActorId : (entry.ActorId ?? currentUserService.UserId);
        var actorName = !string.IsNullOrWhiteSpace(entry.ActorName)
            ? entry.ActorName.Trim()
            : currentUserService.ActorDisplay;
        var actorRole = !string.IsNullOrWhiteSpace(entry.ActorRole)
            ? entry.ActorRole.Trim()
            : currentUserService.Role ?? "System";

        var note = string.IsNullOrWhiteSpace(entry.Note) ? null : entry.Note.Trim();
        if (note is { Length: > 1000 })
        {
            note = note[..1000];
        }

        return new AuditLog
        {
            Id = Guid.NewGuid(),
            EntityType = entry.EntityType.Trim(),
            EntityId = entry.EntityId,
            EntityCode = entry.EntityCode.Trim(),
            Action = entry.Action.Trim(),
            ActorId = actorId,
            ActorName = actorName,
            ActorRole = actorRole,
            PreviousStatus = entry.PreviousStatus,
            NewStatus = entry.NewStatus,
            OldValuesJson = entry.OldValues is null ? null : JsonSerializer.Serialize(entry.OldValues, JsonOptions),
            NewValuesJson = entry.NewValues is null ? null : JsonSerializer.Serialize(entry.NewValues, JsonOptions),
            Note = note,
            TraceId = currentUserService.TraceId,
            OccurredAt = dateTimeProvider.UtcNow
        };
    }
}
