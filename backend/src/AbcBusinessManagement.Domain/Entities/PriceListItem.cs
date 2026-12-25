using AbcBusinessManagement.Domain.Common;

namespace AbcBusinessManagement.Domain.Entities;

public class PriceListItem : BaseEntity
{
    public Guid PriceListId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; } = 8m;
    public string? Description { get; set; }
    public int SortOrder { get; set; } = 1;

    public PriceList PriceList { get; set; } = null!;
}
