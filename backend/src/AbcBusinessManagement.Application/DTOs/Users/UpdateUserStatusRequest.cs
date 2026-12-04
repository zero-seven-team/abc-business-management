namespace AbcBusinessManagement.Application.DTOs.Users;

public sealed class UpdateUserStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}
