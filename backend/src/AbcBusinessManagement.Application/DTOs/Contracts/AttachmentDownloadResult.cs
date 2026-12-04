namespace AbcBusinessManagement.Application.DTOs.Contracts;

public sealed class AttachmentDownloadResult
{
    public Stream Content { get; init; } = Stream.Null;
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = "application/octet-stream";
}
