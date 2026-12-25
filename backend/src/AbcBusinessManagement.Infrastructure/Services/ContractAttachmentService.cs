using System.Globalization;
using AbcBusinessManagement.Application.DTOs.AuditLogs;
using AbcBusinessManagement.Application.DTOs.Contracts;
using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;
using AbcBusinessManagement.Domain.Entities;
using AbcBusinessManagement.Infrastructure.Options;
using AbcBusinessManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class ContractAttachmentService(
    ApplicationDbContext dbContext,
    ICurrentUserService currentUserService,
    IAuditLogService auditLogService,
    IDateTimeProvider dateTimeProvider,
    IOptions<FileStorageOptions> fileStorageOptions,
    IHostEnvironment hostEnvironment,
    ILogger<ContractAttachmentService> logger) : IContractAttachmentService
{
    private const string LegacyRelativePrefix = "uploads/contracts/";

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
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM contracts WHERE id = {contractId} FOR UPDATE",
                cancellationToken);
        }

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
                "Không thể thêm tệp đính kèm ở trạng thái hiện tại của hợp đồng. Chỉ cho phép cập nhật tệp khi hợp đồng ở trạng thái Bản nháp hoặc Yêu cầu chỉnh sửa.");
        }

        if (files is null || files.Count == 0)
        {
            throw new DomainException(
                "INVALID_ATTACHMENT",
                "Vui lòng chọn ít nhất một tệp đính kèm để tải lên.");
        }

        var options = fileStorageOptions.Value;
        var maxFiles = options.MaxFilesPerRequest > 0 ? options.MaxFilesPerRequest : 10;
        var maxPerContract = options.MaxAttachmentsPerContract > 0 ? options.MaxAttachmentsPerContract : 20;
        var maxFileSizeBytes = options.MaxFileSizeBytes > 0
            ? options.MaxFileSizeBytes
            : AuditConstants.MaxAttachmentSizeBytes;

        if (files.Count > maxFiles)
        {
            throw new DomainException(
                "INVALID_ATTACHMENT",
                $"Mỗi lần tải lên chỉ được phép tối đa {maxFiles} tệp đính kèm.");
        }

        var existingCount = await dbContext.ContractAttachments
            .CountAsync(x => x.ContractId == contractId, cancellationToken);

        if (existingCount + files.Count > maxPerContract)
        {
            throw new DomainException(
                "INVALID_ATTACHMENT",
                $"Mỗi hợp đồng chỉ được đính kèm tối đa {maxPerContract} tệp (hiện đã có {existingCount} tệp).");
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

            if (file.Length > maxFileSizeBytes)
            {
                var sizeMb = (file.Length / (1024.0 * 1024.0)).ToString("F1", CultureInfo.InvariantCulture);
                var limitMb = (maxFileSizeBytes / (1024.0 * 1024.0)).ToString("0.#", CultureInfo.InvariantCulture);
                validationErrors.Add(
                    $"Tệp '{sanitizedFileName}' có dung lượng {sizeMb} MB, vượt quá giới hạn tối đa {limitMb} MB/tệp.");
                continue;
            }

            if (!await HasValidMagicBytesAsync(file, extension, cancellationToken))
            {
                validationErrors.Add(
                    $"Tệp '{sanitizedFileName}' có nội dung không khớp với định dạng '{extension}'.");
                continue;
            }

            validatedItems.Add((file, sanitizedFileName, expectedMimeType));
        }

        if (validationErrors.Count > 0)
        {
            throw new DomainException("INVALID_ATTACHMENT", string.Join(" ", validationErrors));
        }

        var uploadRoot = ResolveStorageRoot(options, hostEnvironment);
        var relativeFolder = $"uploads/contracts/{contractId:D}";
        var physicalFolder = Path.Combine(uploadRoot, contractId.ToString("D"));
        Directory.CreateDirectory(physicalFolder);

        var uploadedAt = dateTimeProvider.UtcNow;
        var uploadedBy = currentUserService.ActorDisplay;
        var entities = new List<ContractAttachment>(validatedItems.Count);
        var savedPhysicalPaths = new List<string>(validatedItems.Count);

        try
        {
            foreach (var (item, sanitizedFileName, contentType) in validatedItems)
            {
                var safeExtension = Path.GetExtension(sanitizedFileName).ToLowerInvariant();
                var storedFileName = $"{Guid.NewGuid():N}{safeExtension}";
                var storedRelativePath = $"{relativeFolder}/{storedFileName}";
                var physicalPath = ResolvePhysicalPath(uploadRoot, storedRelativePath);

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
                    FilePath = storedRelativePath,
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
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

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

        var uploadRoot = ResolveStorageRoot(fileStorageOptions.Value, hostEnvironment);
        var physicalPath = ResolvePhysicalPath(uploadRoot, attachment.FilePath);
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
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        if (dbContext.Database.IsNpgsql())
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT id FROM contracts WHERE id = {contractId} FOR UPDATE",
                cancellationToken);
        }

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
                "Không thể xóa tệp đính kèm ở trạng thái hiện tại của hợp đồng. Chỉ cho phép cập nhật tệp khi hợp đồng ở trạng thái Bản nháp hoặc Yêu cầu chỉnh sửa.");
        }

        var attachment = await dbContext.ContractAttachments
            .FirstOrDefaultAsync(x => x.Id == attachmentId && x.ContractId == contractId, cancellationToken);

        if (attachment is null)
        {
            throw new DomainException(
                "ATTACHMENT_NOT_FOUND",
                $"Không tìm thấy tệp đính kèm '{attachmentId}' thuộc hợp đồng '{contractId}'.");
        }

        var uploadRoot = ResolveStorageRoot(fileStorageOptions.Value, hostEnvironment);
        var physicalPath = ResolvePhysicalPath(uploadRoot, attachment.FilePath);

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
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        TryDeletePhysicalFile(physicalPath);

        logger.LogInformation(
            "Deleted attachment {AttachmentId} ({FileName}) from contract {ContractId}",
            attachment.Id,
            attachment.FileName,
            contractId);
    }

    internal static string ResolveStorageRoot(FileStorageOptions options, IHostEnvironment hostEnvironment)
    {
        var configured = string.IsNullOrWhiteSpace(options.UploadPath)
            ? "uploads/contracts"
            : options.UploadPath.Trim();

        return Path.IsPathRooted(configured)
            ? Path.GetFullPath(configured)
            : Path.GetFullPath(Path.Combine(hostEnvironment.ContentRootPath, configured));
    }

    internal static string ResolvePhysicalPath(string uploadRoot, string storedFilePath)
    {
        if (string.IsNullOrWhiteSpace(storedFilePath))
        {
            throw new DomainException("ATTACHMENT_NOT_FOUND", "Đường dẫn tệp đính kèm không hợp lệ.");
        }

        var normalized = storedFilePath.Replace('\\', '/').TrimStart('/');
        if (normalized.StartsWith(LegacyRelativePrefix, StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[LegacyRelativePrefix.Length..];
        }

        var relative = normalized.Replace('/', Path.DirectorySeparatorChar);
        var rootFull = Path.GetFullPath(uploadRoot);
        var rootWithSeparator = rootFull.EndsWith(Path.DirectorySeparatorChar)
            ? rootFull
            : rootFull + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(Path.Combine(rootFull, relative));

        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("ATTACHMENT_NOT_FOUND", "Đường dẫn tệp đính kèm không hợp lệ.");
        }

        return fullPath;
    }

    private static async Task<bool> HasValidMagicBytesAsync(
        AttachmentFileUploadItem file,
        string extension,
        CancellationToken cancellationToken)
    {
        var header = new byte[8];
        var totalRead = 0;

        await using var stream = file.OpenReadStream();
        while (totalRead < header.Length)
        {
            var read = await stream.ReadAsync(header.AsMemory(totalRead, header.Length - totalRead), cancellationToken);
            if (read == 0)
            {
                break;
            }

            totalRead += read;
        }

        if (string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return totalRead >= 5 &&
                   header[0] == 0x25 && // %
                   header[1] == 0x50 && // P
                   header[2] == 0x44 && // D
                   header[3] == 0x46 && // F
                   header[4] == 0x2D;   // -
        }

        if (string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(extension, ".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return totalRead >= 4 &&
                   header[0] == 0x50 && // P
                   header[1] == 0x4B && // K
                   ((header[2] == 0x03 && header[3] == 0x04) ||
                    (header[2] == 0x05 && header[3] == 0x06) ||
                    (header[2] == 0x07 && header[3] == 0x08));
        }

        return false;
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

        // Chuẩn hóa cả dấu phân cách Windows (\) trước khi lấy tên tệp để an toàn trên cả Linux lẫn Windows
        var normalizedSeparators = rawFileName.Trim().Replace('\\', '/');
        var fileName = Path.GetFileName(normalizedSeparators);
        fileName = fileName.Replace('\\', '_').Replace('/', '_');
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(invalidChar, '_');
        }

        return fileName.Length > 200 ? fileName[^200..] : fileName;
    }
}
