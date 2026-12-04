namespace AbcBusinessManagement.Application.DTOs.Customers;

public sealed class UpdateCustomerStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}
