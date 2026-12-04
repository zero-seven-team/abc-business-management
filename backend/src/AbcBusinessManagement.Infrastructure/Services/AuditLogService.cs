using System.Text.Json;
using AbcBusinessManagement.Application.Common.Models;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class AuditLogService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService) : IAuditLogService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
            var entityType = query.EntityType.Trim();
            logs = logs.Where(x => EF.Functions.ILike(x.EntityType, entityType));
        }

        if (query.EntityId.HasValue)
        {
            logs = logs.Where(x => x.EntityId == query.EntityId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim();
            logs = logs.Where(x => EF.Functions.ILike(x.Action, action));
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
            var fromUtc = DateTime.SpecifyKind(query.FromDate.Value, DateTimeKind.Utc);
            logs = logs.Where(x => x.OccurredAt >= fromUtc);
        }

        if (query.ToDate.HasValue)
        {
            var toUtc = DateTime.SpecifyKind(query.ToDate.Value, DateTimeKind.Utc);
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
        var actorId = entry.ActorId ?? currentUserService.UserId;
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
            OccurredAt = DateTime.UtcNow
        };
    }
}
