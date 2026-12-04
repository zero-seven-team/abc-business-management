namespace AbcBusinessManagement.Application.DTOs.Users;

public sealed class UserQueryRequest
{
    public string? Search { get; init; }
    public string? Role { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
