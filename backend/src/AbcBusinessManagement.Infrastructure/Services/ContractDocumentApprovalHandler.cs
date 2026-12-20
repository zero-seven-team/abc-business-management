using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class ContractDocumentApprovalHandler(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService) : IDocumentApprovalHandler
{
    public string DocumentTypeCode => DocumentTypeCodes.Contract;

    public async Task<string?> GetCurrentStatusAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Contracts
            .AsNoTracking()
            .Where(x => x.Id == documentId)
            .Select(x => x.Status)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DocumentProgressHeader?> GetProgressHeaderAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Contracts
            .AsNoTracking()
            .Where(x => x.Id == documentId)
            .Select(x => new DocumentProgressHeader(x.Id, x.ContractCode, x.ContractName, x.Status))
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

        return await dbContext.Contracts
            .AsNoTracking()
            .Where(c => documentIds.Contains(c.Id))
            .Select(c => new
            {
                c.Id,
                CustomerName = c.Customer.CompanyName,
                c.ContractValue
            })
            .ToDictionaryAsync(
                c => c.Id,
                c => new PendingDocumentMetadata(c.CustomerName, c.ContractValue),
                cancellationToken);
    }

    public async Task<DocumentApprovalSnapshot> ValidateForSubmitAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM contracts WHERE id = {documentId} FOR UPDATE",
                cancellationToken);
        }

        var contract = await dbContext.Contracts
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Attachments)
            .FirstOrDefaultAsync(x => x.Id == documentId, cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{documentId}'.");
        }

        // Quy tắc CTR-04: Hợp đồng bị từ chối là bất biến, phải Clone thành bản nháp mới
        if (string.Equals(contract.Status, ContractStatusConstants.Rejected, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CONTRACT_REJECTED_IMMUTABLE",
                $"Hợp đồng '{contract.ContractCode}' đã bị từ chối nên không thể gửi duyệt lại trực tiếp. Vui lòng nhân bản để tạo hợp đồng nháp mới.");
        }

        // Quy tắc CTR-02 & CTR-03: Chỉ gửi duyệt được khi đang ở Draft hoặc RevisionRequested
        if (!ContractStatusConstants.IsEditable(contract.Status))
        {
            throw new DomainException(
                "CONTRACT_SUBMIT_FORBIDDEN",
                $"Không thể gửi duyệt hợp đồng '{contract.ContractCode}' ở trạng thái hiện tại. Chỉ được phép gửi duyệt hợp đồng ở trạng thái Bản nháp hoặc Yêu cầu chỉnh sửa.");
        }

        if (contract.Customer is null ||
            !string.Equals(contract.Customer.Status, AuditConstants.ActiveCustomerStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "CUSTOMER_INACTIVE",
                $"Khách hàng '{contract.Customer?.CustomerCode}' hiện đang ngưng hoạt động, không thể gửi duyệt hợp đồng.");
        }

        if (string.IsNullOrWhiteSpace(contract.ContractName) ||
            contract.ContractValue <= 0 ||
            contract.EffectiveFrom > contract.EffectiveTo ||
            string.IsNullOrWhiteSpace(contract.PaymentTerms) ||
            string.IsNullOrWhiteSpace(contract.ServiceTerms))
        {
            throw new DomainException(
                "CONTRACT_SUBMIT_FORBIDDEN",
                $"Hợp đồng '{contract.ContractCode}' chưa đủ thông tin thương mại hợp lệ để gửi duyệt.");
        }

        // Quy tắc CTR-02: Bắt buộc có ít nhất 1 tệp đính kèm trước khi gửi duyệt
        if (contract.Attachments.Count == 0)
        {
            throw new DomainException(
                "CONTRACT_ATTACHMENT_REQUIRED",
                $"Hợp đồng '{contract.ContractCode}' cần có ít nhất 1 tệp đính kèm trước khi gửi duyệt.");
        }

        return new DocumentApprovalSnapshot
        {
            DocumentId = contract.Id,
            DocumentCode = contract.ContractCode,
            DocumentTitle = contract.ContractName,
            CurrentStatus = contract.Status,
            AuditEntityType = AuditActionConstants.EntityTypes.Contract
        };
    }

    public Task<DocumentStatusTransition> OnWorkflowSubmittedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default) =>
        TransitionContractStatusAsync(documentId, ContractStatusConstants.Submitted, cancellationToken);

    public Task<DocumentStatusTransition> OnWorkflowStepApprovedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        int completedStepOrder,
        int nextStepOrder,
        CancellationToken cancellationToken = default) =>
        TransitionContractStatusAsync(documentId, ContractStatusConstants.UnderReview, cancellationToken);

    public Task<DocumentStatusTransition> OnWorkflowApprovedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        CancellationToken cancellationToken = default) =>
        TransitionContractStatusAsync(documentId, ContractStatusConstants.Approved, cancellationToken);

    public Task<DocumentStatusTransition> OnWorkflowRejectedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        string reason,
        CancellationToken cancellationToken = default) =>
        TransitionContractStatusAsync(documentId, ContractStatusConstants.Rejected, cancellationToken);

    public Task<DocumentStatusTransition> OnWorkflowRevisionRequestedAsync(
        Guid documentId,
        Guid workflowInstanceId,
        string reason,
        CancellationToken cancellationToken = default) =>
        TransitionContractStatusAsync(documentId, ContractStatusConstants.RevisionRequested, cancellationToken);

    private async Task<DocumentStatusTransition> TransitionContractStatusAsync(
        Guid documentId,
        string targetStatus,
        CancellationToken cancellationToken)
    {
        var contract = await dbContext.Contracts
            .FirstOrDefaultAsync(x => x.Id == documentId, cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{documentId}'.");
        }

        var previousStatus = contract.Status;
        contract.Status = targetStatus;
        contract.UpdatedBy = currentUserService.ActorDisplay;
        contract.UpdatedAt = DateTime.UtcNow;

        return new DocumentStatusTransition(
            previousStatus,
            targetStatus,
            AuditActionConstants.EntityTypes.Contract);
    }
}
