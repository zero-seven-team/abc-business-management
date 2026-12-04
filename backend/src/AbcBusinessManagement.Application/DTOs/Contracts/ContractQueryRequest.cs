namespace AbcBusinessManagement.Application.DTOs.Contracts;

public sealed class ContractQueryRequest
{
    public string? Search { get; init; }
    public Guid? CustomerId { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public string? SortBy { get; init; } = "createdAt";
    public string? SortDir { get; init; } = "desc";
}
