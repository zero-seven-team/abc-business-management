using AbcBusinessManagement.Domain.Common;

namespace AbcBusinessManagement.Domain.Entities;

public class ActualVolumeItem : BaseEntity
{
    public Guid ActualVolumeRecordId { get; set; }
    public string ServiceCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string ServiceCategory { get; set; } = string.Empty;
    public string UnitOfMeasure { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public DateOnly? OperationDate { get; set; }
    public string? ReferenceNo { get; set; }
    public string? Notes { get; set; }
    public Guid? PriceListItemId { get; set; }
    public int SortOrder { get; set; } = 1;

    public ActualVolumeRecord ActualVolumeRecord { get; set; } = null!;
    public PriceListItem? PriceListItem { get; set; }
}
