using System.Globalization;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class ContractAttachmentService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    ILogger<ContractAttachmentService> logger) : IContractAttachmentService
{
    private static readonly Dictionary<string, string> CanonicalContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
    };

    public async Task<UploadContractAttachmentsResponse> UploadAttachmentsAsync(
        Guid contractId,
        IReadOnlyList<AttachmentFileUploadItem> files,
        CancellationToken cancellationToken = default)
    {
        var contract = await dbContext.Contracts
            .AsNoTracking()
            .Where(x => x.Id == contractId)
            .Select(x => new { x.Id, x.ContractCode, x.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{contractId}' để đính kèm tệp.");
        }

        if (!ContractStatusConstants.IsEditable(contract.Status))
        {
            throw new DomainException(
                "CONTRACT_EDIT_FORBIDDEN",
                $"Không thể thêm tệp đính kèm khi hợp đồng đang ở trạng thái '{contract.Status}'. Chỉ cho phép cập nhật tệp khi hợp đồng ở Bản nháp (Draft) hoặc Yêu cầu chỉnh sửa (RevisionRequested).");
        }

        if (files is null || files.Count == 0)
        {
            throw new DomainException(
                "INVALID_ATTACHMENT",
                "Vui lòng chọn ít nhất một tệp đính kèm để tải lên.");
        }

        var validationErrors = new List<string>();
        var validatedItems = new List<(AttachmentFileUploadItem Item, string SanitizedFileName, string ContentType)>();

        foreach (var file in files)
        {
            var sanitizedFileName = SanitizeFileName(file.FileName);
            var extension = Path.GetExtension(sanitizedFileName);

            if (string.IsNullOrWhiteSpace(sanitizedFileName) ||
                string.IsNullOrWhiteSpace(extension) ||
                !CanonicalContentTypes.TryGetValue(extension, out var expectedMimeType))
            {
                validationErrors.Add(
                    $"Tệp '{sanitizedFileName}' không hợp lệ. Hệ thống chỉ hỗ trợ định dạng .pdf, .docx, .xlsx.");
                continue;
            }

            var incomingContentType = file.ContentType?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(incomingContentType) &&
                !string.Equals(incomingContentType, expectedMimeType, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(incomingContentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase))
            {
                validationErrors.Add(
                    $"Tệp '{sanitizedFileName}' có Content-Type '{incomingContentType}' không khớp với định dạng '{extension}'.");
                continue;
            }

            if (file.Length <= 0)
            {
                validationErrors.Add(
                    $"Tệp '{sanitizedFileName}' không được rỗng (0 byte).");
                continue;
            }

            if (file.Length > AuditConstants.MaxAttachmentSizeBytes)
            {
                var sizeMb = (file.Length / (1024.0 * 1024.0)).ToString("F1", CultureInfo.InvariantCulture);
                validationErrors.Add(
                    $"Tệp '{sanitizedFileName}' có dung lượng {sizeMb} MB, vượt quá giới hạn tối đa 20 MB/tệp.");
                continue;
            }

            validatedItems.Add((file, sanitizedFileName, expectedMimeType));
        }

        if (validationErrors.Count > 0)
        {
            throw new DomainException("INVALID_ATTACHMENT", string.Join(" ", validationErrors));
        }

        var relativeFolder = $"uploads/contracts/{contractId:D}";
        var physicalFolder = Path.Combine(AppContext.BaseDirectory, "uploads", "contracts", contractId.ToString("D"));
        Directory.CreateDirectory(physicalFolder);

        var uploadedAt = DateTime.UtcNow;
        var uploadedBy = currentUserService.ActorDisplay;
        var entities = new List<ContractAttachment>(validatedItems.Count);
        var savedPhysicalPaths = new List<string>(validatedItems.Count);

        try
        {
            foreach (var (item, sanitizedFileName, contentType) in validatedItems)
            {
                var storedFileName = $"{Guid.NewGuid():N}_{sanitizedFileName}";
                var physicalPath = Path.Combine(physicalFolder, storedFileName);

                await using (var sourceStream = item.OpenReadStream())
                await using (var targetStream = new FileStream(physicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    await sourceStream.CopyToAsync(targetStream, cancellationToken);
                }

                savedPhysicalPaths.Add(physicalPath);

                entities.Add(new ContractAttachment
                {
                    Id = Guid.NewGuid(),
                    ContractId = contractId,
                    FileName = sanitizedFileName,
                    StoredFileName = storedFileName,
                    FilePath = $"{relativeFolder}/{storedFileName}",
                    ContentType = contentType,
                    FileSize = item.Length,
                    UploadedBy = uploadedBy,
                    UploadedAt = uploadedAt
                });
            }

            dbContext.ContractAttachments.AddRange(entities);
            auditLogService.AddEntry(new AuditLogEntryInput
            {
                EntityType = AuditActionConstants.EntityTypes.Contract,
                EntityId = contract.Id,
                EntityCode = contract.ContractCode,
                Action = AuditActionConstants.Actions.UploadAttachment,
                PreviousStatus = contract.Status,
                NewStatus = contract.Status,
                NewValues = new
                {
                    Files = entities.Select(x => new { x.Id, x.FileName, x.FileSize, x.ContentType }).ToList()
                },
                Note = $"Tải lên {entities.Count} tệp đính kèm cho hợp đồng {contract.ContractCode}."
            });

            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            foreach (var path in savedPhysicalPaths)
            {
                TryDeletePhysicalFile(path);
            }

            throw;
        }

        logger.LogInformation(
            "Uploaded {Count} attachment(s) for contract {ContractId} by {Actor}",
            entities.Count,
            contractId,
            uploadedBy);

        return new UploadContractAttachmentsResponse
        {
            ContractId = contractId,
            UploadedCount = entities.Count,
            Attachments = entities.Select(x => new ContractAttachmentResponse
            {
                Id = x.Id,
                ContractId = x.ContractId,
                FileName = x.FileName,
                ContentType = x.ContentType,
                FileSize = x.FileSize,
                UploadedBy = x.UploadedBy,
                UploadedAt = x.UploadedAt
            }).ToList()
        };
    }

    public async Task<AttachmentDownloadResult> DownloadAttachmentAsync(
        Guid contractId,
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        var attachment = await dbContext.ContractAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == attachmentId && x.ContractId == contractId, cancellationToken);

        if (attachment is null)
        {
            throw new DomainException(
                "ATTACHMENT_NOT_FOUND",
                $"Không tìm thấy tệp đính kèm '{attachmentId}' thuộc hợp đồng '{contractId}'.");
        }

        var physicalPath = ResolvePhysicalPath(attachment);
        if (!File.Exists(physicalPath))
        {
            throw new DomainException(
                "ATTACHMENT_NOT_FOUND",
                $"Tệp vật lý '{attachment.FileName}' không còn tồn tại trên máy chủ.");
        }

        var stream = new FileStream(physicalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return new AttachmentDownloadResult
        {
            Content = stream,
            FileName = attachment.FileName,
            ContentType = string.IsNullOrWhiteSpace(attachment.ContentType)
                ? "application/octet-stream"
                : attachment.ContentType
        };
    }

    public async Task DeleteAttachmentAsync(
        Guid contractId,
        Guid attachmentId,
        CancellationToken cancellationToken = default)
    {
        var contract = await dbContext.Contracts
            .AsNoTracking()
            .Where(x => x.Id == contractId)
            .Select(x => new { x.Id, x.ContractCode, x.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (contract is null)
        {
            throw new DomainException(
                "CONTRACT_NOT_FOUND",
                $"Không tìm thấy hợp đồng với mã định danh '{contractId}'.");
        }

        if (!ContractStatusConstants.IsEditable(contract.Status))
        {
            throw new DomainException(
                "CONTRACT_EDIT_FORBIDDEN",
                $"Không thể xóa tệp đính kèm khi hợp đồng đang ở trạng thái '{contract.Status}'. Chỉ cho phép cập nhật tệp khi hợp đồng ở Bản nháp (Draft) hoặc Yêu cầu chỉnh sửa (RevisionRequested).");
        }

        var attachment = await dbContext.ContractAttachments
            .FirstOrDefaultAsync(x => x.Id == attachmentId && x.ContractId == contractId, cancellationToken);

        if (attachment is null)
        {
            throw new DomainException(
                "ATTACHMENT_NOT_FOUND",
                $"Không tìm thấy tệp đính kèm '{attachmentId}' thuộc hợp đồng '{contractId}'.");
        }

        var physicalPath = ResolvePhysicalPath(attachment);

        dbContext.ContractAttachments.Remove(attachment);
        auditLogService.AddEntry(new AuditLogEntryInput
        {
            EntityType = AuditActionConstants.EntityTypes.Contract,
            EntityId = contract.Id,
            EntityCode = contract.ContractCode,
            Action = AuditActionConstants.Actions.DeleteAttachment,
            PreviousStatus = contract.Status,
            NewStatus = contract.Status,
            OldValues = new
            {
                attachment.Id,
                attachment.FileName,
                attachment.FileSize,
                attachment.ContentType
            },
            Note = $"Xóa tệp đính kèm '{attachment.FileName}' khỏi hợp đồng {contract.ContractCode}."
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        TryDeletePhysicalFile(physicalPath);

        logger.LogInformation(
            "Deleted attachment {AttachmentId} ({FileName}) from contract {ContractId}",
            attachment.Id,
            attachment.FileName,
            contractId);
    }

    private static string ResolvePhysicalPath(ContractAttachment attachment)
    {
        var baseRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "uploads", "contracts"));
        var relative = attachment.FilePath.Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, relative));
        if (!fullPath.StartsWith(baseRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("ATTACHMENT_NOT_FOUND", "Đường dẫn tệp đính kèm không hợp lệ.");
        }

        return fullPath;
    }

    private void TryDeletePhysicalFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception cleanupEx)
        {
            logger.LogWarning(cleanupEx, "Failed to clean up file {FilePath}", path);
        }
    }

    private static string SanitizeFileName(string? rawFileName)
    {
        if (string.IsNullOrWhiteSpace(rawFileName))
        {
            return string.Empty;
        }

        var fileName = Path.GetFileName(rawFileName.Trim());
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(invalidChar, '_');
        }

        return fileName.Length > 200 ? fileName[^200..] : fileName;
    }
}
