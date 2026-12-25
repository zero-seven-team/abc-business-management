using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class PriceListDocumentApprovalHandler(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    IAuditLogService auditLogService) : IDocumentApprovalHandler
{
    public string DocumentTypeCode => DocumentTypeCodes.PriceList;

    public async Task<string?> GetCurrentStatusAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PriceLists
            .AsNoTracking()
            .Where(x => x.Id == documentId)
            .Select(x => x.Status)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DocumentProgressHeader?> GetProgressHeaderAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PriceLists
            .AsNoTracking()
            .Where(x => x.Id == documentId)
            .Select(x => new DocumentProgressHeader(x.Id, x.PriceListCode, x.Name, x.Status))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, PendingDocumentMetadata>> GetPendingMetadataAsync(
        IReadOnlyCollection<Guid> documentIds,
        CancellationToken cancellationToken = default)
    {
        if (documentIds.Count == 0)
        {
            return new Dictionary<Guid, PendingDocumentMetadata>();
        }

        return await dbContext.PriceLists
            .AsNoTracking()
            .Where(p => documentIds.Contains(p.Id))
            .Select(p => new
            {
                p.Id,
                CustomerName = p.Customer.CompanyName,
                ItemCount = p.Items.Count
            })
            .ToDictionaryAsync(
                p => p.Id,
                p => new PendingDocumentMetadata(
                    p.CustomerName,
                    null,
                    $"{p.ItemCount} hạng mục giá"),
                cancellationToken);
    }

    public async Task<DocumentApprovalSnapshot> ValidateForSubmitAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM price_lists WHERE id = {documentId} FOR UPDATE",
                cancellationToken);
        }

        var priceList = await dbContext.PriceLists
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Contract)
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == documentId, cancellationToken);

        if (priceList is null)
        {
            throw new DomainException(
                "PRICE_LIST_NOT_FOUND",
                $"Không tìm thấy bảng giá với mã định danh '{documentId}'.");
        }

        if (priceList.IsReferencedByBilling)
        {
            throw new DomainException(
                "PRICE_LIST_BILLING_LOCKED",
                $"Bảng giá '{priceList.PriceListCode}' đã tham chiếu tính phí nên không thể trình duyệt lại trực tiếp. Vui lòng tạo phiên bản mới.");
        }

        // Quy tắc PRC-06: Cho phép gửi duyệt từ Draft, RevisionRequested và cả Rejected
        if (!PriceListStatusConstants.IsEditable(priceList.Status))
        {
            throw new DomainException(
                "PRICE_LIST_SUBMIT_FORBIDDEN",
                $"Không thể gửi duyệt bảng giá '{priceList.PriceListCode}' ở trạng thái '{PriceListStatusConstants.GetVietnameseLabel(priceList.Status)}'.");
        }

        if (priceList.Customer is null ||
            !string.Equals(priceList.Customer.Status, AuditConstants.ActiveCustomerStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CUSTOMER_INACTIVE",
                $"Khách hàng '{priceList.Customer?.CustomerCode}' hiện đang tạm ngưng hoạt động, không thể gửi duyệt bảng giá.");
        }

        if (string.Equals(priceList.ScopeType, PriceListScopeTypes.Contract, StringComparison.OrdinalIgnoreCase))
        {
            if (priceList.Contract is null ||
                (priceList.Contract.Status != ContractStatusConstants.Approved &&
                 priceList.Contract.Status != ContractStatusConstants.Active))
            {
                throw new DomainException(
                    "PRICE_LIST_SCOPE_INVALID",
                    "Hợp đồng áp dụng bảng giá phải ở trạng thái Đã phê duyệt hoặc Đang hiệu lực.");
            }
        }

        if (priceList.ValidFrom > priceList.ValidTo || priceList.Items.Count == 0)
        {
            throw new DomainException(
                "PRICE_LIST_SUBMIT_FORBIDDEN",
                $"Bảng giá '{priceList.PriceListCode}' chưa đủ thông tin hiệu lực hoặc chưa có hạng mục đơn giá nào.");
        }

        await PriceListOverlapHelper.AcquireScopeLockAsync(
            dbContext,
            priceList.CustomerId,
            priceList.ContractId,
            priceList.ServiceCategory,
            cancellationToken);

        await PriceListOverlapHelper.EnsureNoIndependentOverlapAsync(
            dbContext,
            priceList.CustomerId,
            priceList.ContractId,
            priceList.ServiceCategory,
            priceList.ValidFrom,
            priceList.ValidTo,
            priceList.RootPriceListId,
            priceList.Id,
            includeApproved: true,
            cancellationToken);

        return new DocumentApprovalSnapshot
        {
            DocumentId = priceList.Id,
            DocumentCode = priceList.PriceListCode,
            DocumentTitle = priceList.Name,
            CurrentStatus = priceList.Status,
            AuditEntityType = AuditActionConstants.EntityTypes.PriceList
        };
    }

    public Task<DocumentStatusTransition> OnWorkflowSubmittedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default) =>
        TransitionSimpleStatusAsync(documentId, PriceListStatusConstants.Submitted, cancellationToken);

    public Task<DocumentStatusTransition> OnWorkflowStepApprovedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        int completedStepOrder,
        int nextStepOrder,
        CancellationToken cancellationToken = default) =>
        TransitionSimpleStatusAsync(documentId, PriceListStatusConstants.UnderReview, cancellationToken);

    public async Task<DocumentStatusTransition> OnWorkflowApprovedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default)
    {
        var priceList = await dbContext.PriceLists
            .FirstOrDefaultAsync(x => x.Id == documentId, cancellationToken);

        if (priceList is null)
        {
            throw new DomainException(
                "PRICE_LIST_NOT_FOUND",
                $"Không tìm thấy bảng giá với mã định danh '{documentId}'.");
        }

        await PriceListOverlapHelper.AcquireScopeLockAsync(
            dbContext,
            priceList.CustomerId,
            priceList.ContractId,
            priceList.ServiceCategory,
            cancellationToken);

        // Chặn xung đột thời gian hiệu lực với bảng giá độc lập khác đang Effective (PRC-03)
        await PriceListOverlapHelper.EnsureNoIndependentOverlapAsync(
            dbContext,
            priceList.CustomerId,
            priceList.ContractId,
            priceList.ServiceCategory,
            priceList.ValidFrom,
            priceList.ValidTo,
            priceList.RootPriceListId,
            priceList.Id,
            includeApproved: false,
            cancellationToken);

        var previousStatus = priceList.Status;
        var todayVn = dateTimeProvider.TodayVietnam;
        var nowUtc = dateTimeProvider.UtcNow;
        var actorDisplay = currentUserService.ActorDisplay;
        var actorRole = currentUserService.Role ?? RoleConstants.Management;

        string targetStatus;
        if (priceList.ValidTo < todayVn)
        {
            targetStatus = PriceListStatusConstants.Expired;
            priceList.ApprovedAt = nowUtc;
        }
        else if (priceList.ValidFrom <= todayVn)
        {
            // Hạ bản cũ cùng chuỗi bằng ExecuteUpdateAsync trước khi đánh dấu bản mới Effective (tránh 23P01)
            await PriceListOverlapHelper.SupersedeSameChainPredecessorsAsync(
                dbContext,
                auditLogService,
                priceList,
                nowUtc,
                currentUserService.UserId,
                actorDisplay,
                actorRole,
                cancellationToken);

            targetStatus = PriceListStatusConstants.Effective;
            priceList.ApprovedAt = nowUtc;
            priceList.EffectiveAt = nowUtc;
        }
        else
        {
            targetStatus = PriceListStatusConstants.Approved;
            priceList.ApprovedAt = nowUtc;
        }

        priceList.Status = targetStatus;
        priceList.UpdatedBy = actorDisplay;
        priceList.UpdatedAt = nowUtc;
        priceList.RowVersion += 1;

        return new DocumentStatusTransition(
            previousStatus,
            targetStatus,
            AuditActionConstants.EntityTypes.PriceList);
    }

    public Task<DocumentStatusTransition> OnWorkflowRejectedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        string reason,
        CancellationToken cancellationToken = default) =>
        TransitionSimpleStatusAsync(documentId, PriceListStatusConstants.Rejected, cancellationToken);

    public Task<DocumentStatusTransition> OnWorkflowRevisionRequestedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        string reason,
        CancellationToken cancellationToken = default) =>
        TransitionSimpleStatusAsync(documentId, PriceListStatusConstants.RevisionRequested, cancellationToken);

    private async Task<DocumentStatusTransition> TransitionSimpleStatusAsync(
        Guid documentId,
        string targetStatus,
        CancellationToken cancellationToken)
    {
        var priceList = await dbContext.PriceLists
            .FirstOrDefaultAsync(x => x.Id == documentId, cancellationToken);

        if (priceList is null)
        {
            throw new DomainException(
                "PRICE_LIST_NOT_FOUND",
                $"Không tìm thấy bảng giá với mã định danh '{documentId}'.");
        }

        var previousStatus = priceList.Status;
        priceList.Status = targetStatus;
        priceList.UpdatedBy = currentUserService.ActorDisplay;
        priceList.UpdatedAt = dateTimeProvider.UtcNow;
        priceList.RowVersion += 1;

        return new DocumentStatusTransition(
            previousStatus,
            targetStatus,
            AuditActionConstants.EntityTypes.PriceList);
    }
}
