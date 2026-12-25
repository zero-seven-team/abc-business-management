using System.Security.Cryptography;
using System.Text;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

public static class PriceListOverlapHelper
{
    public static long ComputeScopeLockKey(Guid customerId, Guid? contractId, string serviceCategory)
    {
        var scopePart = contractId.HasValue ? $"C:{contractId.Value:N}" : $"CU:{customerId:N}";
        var raw = $"PRC-SCOPE:{scopePart}:{serviceCategory.Trim().ToUpperInvariant()}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return BitConverter.ToInt64(hash, 0);
    }

    public static async Task AcquireScopeLockAsync(
        ApplicationDbContext dbContext,
        Guid customerId,
        Guid? contractId,
        string serviceCategory,
        CancellationToken cancellationToken = default)
    {
        if (!dbContext.Database.IsNpgsql())
        {
            return;
        }

        var lockKey = ComputeScopeLockKey(customerId, contractId, serviceCategory);
        await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({lockKey})",
            cancellationToken);
    }

    public static async Task EnsureNoIndependentOverlapAsync(
        ApplicationDbContext dbContext,
        Guid customerId,
        Guid? contractId,
        string serviceCategory,
        DateOnly validFrom,
        DateOnly validTo,
        Guid currentRootPriceListId,
        Guid? excludePriceListId,
        bool includeApproved,
        CancellationToken cancellationToken = default)
    {
        var normalizedCategory = serviceCategory.Trim().ToUpperInvariant();
        var query = dbContext.PriceLists
            .AsNoTracking()
            .Where(p =>
                p.CustomerId == customerId &&
                p.ContractId == contractId &&
                p.ServiceCategory == normalizedCategory &&
                p.RootPriceListId != currentRootPriceListId &&
                p.ValidFrom <= validTo &&
                p.ValidTo >= validFrom);

        if (excludePriceListId.HasValue)
        {
            var excludeId = excludePriceListId.Value;
            query = query.Where(p => p.Id != excludeId);
        }

        query = includeApproved
            ? query.Where(p => p.Status == PriceListStatusConstants.Effective || p.Status == PriceListStatusConstants.Approved)
            : query.Where(p => p.Status == PriceListStatusConstants.Effective);

        var conflicting = await query
            .OrderBy(p => p.ValidFrom)
            .Select(p => new { p.PriceListCode, p.ValidFrom, p.ValidTo, p.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (conflicting is not null)
        {
            throw new DomainException(
                "PRICE_LIST_OVERLAP_CONFLICT",
                $"Thời gian hiệu lực ({validFrom:dd/MM/yyyy} - {validTo:dd/MM/yyyy}) bị chồng lấn với bảng giá '{conflicting.PriceListCode}' ({conflicting.ValidFrom:dd/MM/yyyy} - {conflicting.ValidTo:dd/MM/yyyy}) cùng phạm vi và nhóm dịch vụ.");
        }
    }

    /// <summary>
    /// Hạ trực tiếp các phiên bản cũ đang Effective cùng chuỗi root_price_list_id xuống Superseded
    /// bằng ExecuteUpdateAsync trước khi kích hoạt bản mới sang Effective để tránh lỗi 23P01 do thứ tự batch EF Core,
    /// đồng thời cắt gọn valid_to bản cũ khi bản mới bắt đầu sau ngày valid_from của bản cũ để bảo toàn giá lịch sử.
    /// </summary>
    public static async Task<List<string>> SupersedeSameChainPredecessorsAsync(
        ApplicationDbContext dbContext,
        IAuditLogService auditLogService,
        PriceList activatingPriceList,
        DateTime nowUtc,
        Guid? actorId,
        string actorName,
        string actorRole,
        CancellationToken cancellationToken = default)
    {
        var predecessors = await dbContext.PriceLists
            .AsNoTracking()
            .Where(p =>
                p.Id != activatingPriceList.Id &&
                p.RootPriceListId == activatingPriceList.RootPriceListId &&
                p.Status == PriceListStatusConstants.Effective &&
                p.ValidFrom <= activatingPriceList.ValidTo &&
                p.ValidTo >= activatingPriceList.ValidFrom)
            .OrderBy(p => p.VersionNumber)
            .ToListAsync(cancellationToken);

        var supersededCodes = new List<string>();

        foreach (var oldVersion in predecessors)
        {
            var newValidTo = activatingPriceList.ValidFrom > oldVersion.ValidFrom
                ? activatingPriceList.ValidFrom.AddDays(-1)
                : oldVersion.ValidTo;

            await dbContext.PriceLists
                .Where(p => p.Id == oldVersion.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Status, PriceListStatusConstants.Superseded)
                    .SetProperty(p => p.ValidTo, newValidTo)
                    .SetProperty(p => p.SupersededAt, nowUtc)
                    .SetProperty(p => p.UpdatedBy, actorName)
                    .SetProperty(p => p.UpdatedAt, nowUtc)
                    .SetProperty(p => p.RowVersion, oldVersion.RowVersion + 1),
                    cancellationToken);

            // Tách khỏi ChangeTracker nếu đã được theo dõi trước đó để tránh EF ghi đè lại trạng thái cũ
            var trackedEntry = dbContext.ChangeTracker.Entries<PriceList>()
                .FirstOrDefault(e => e.Entity.Id == oldVersion.Id);
            if (trackedEntry is not null)
            {
                trackedEntry.State = EntityState.Detached;
            }

            auditLogService.AddEntry(new AuditLogEntryInput
            {
                EntityType = AuditActionConstants.EntityTypes.PriceList,
                EntityId = oldVersion.Id,
                EntityCode = oldVersion.PriceListCode,
                Action = AuditActionConstants.Actions.Supersede,
                ActorId = actorId,
                ActorName = actorName,
                ActorRole = actorRole,
                PreviousStatus = PriceListStatusConstants.Effective,
                NewStatus = PriceListStatusConstants.Superseded,
                OldValues = new
                {
                    status = oldVersion.Status,
                    validFrom = oldVersion.ValidFrom,
                    validTo = oldVersion.ValidTo,
                    versionNumber = oldVersion.VersionNumber
                },
                NewValues = new
                {
                    status = PriceListStatusConstants.Superseded,
                    validFrom = oldVersion.ValidFrom,
                    validTo = newValidTo,
                    supersededByCode = activatingPriceList.PriceListCode,
                    supersededByVersion = activatingPriceList.VersionNumber,
                    supersededAt = nowUtc
                },
                Note = newValidTo != oldVersion.ValidTo
                    ? $"Tự động chuyển sang Đã thay thế và cắt gọn ngày kết thúc còn {newValidTo:dd/MM/yyyy} khi phiên bản {activatingPriceList.PriceListCode} (v{activatingPriceList.VersionNumber}) có hiệu lực từ {activatingPriceList.ValidFrom:dd/MM/yyyy}."
                    : $"Tự động chuyển sang Đã thay thế khi phiên bản {activatingPriceList.PriceListCode} (v{activatingPriceList.VersionNumber}) có hiệu lực."
            });

            supersededCodes.Add(oldVersion.PriceListCode);
        }

        return supersededCodes;
    }
}
