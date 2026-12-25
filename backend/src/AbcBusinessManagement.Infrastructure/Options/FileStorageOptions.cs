namespace AbcBusinessManagement.Infrastructure.Options;

public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    public string UploadPath { get; set; } = "uploads/contracts";
    public long MaxFileSizeBytes { get; set; } = 20L * 1024 * 1024;
    public int MaxFilesPerRequest { get; set; } = 10;
    public int MaxAttachmentsPerContract { get; set; } = 20;
}
