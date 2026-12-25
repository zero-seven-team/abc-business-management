using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.Domain.Entities;

public class PriceList : BaseEntity
{
    public string PriceListCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ScopeType { get; set; } = PriceListScopeTypes.Contract;
    public Guid CustomerId { get; set; }
    public Guid? ContractId { get; set; }
    public string ServiceCategory { get; set; } = ServiceCategories.ContainerOps;
    public int VersionNumber { get; set; } = 1;
    public Guid? ParentPriceListId { get; set; }
    public Guid RootPriceListId { get; set; }
    public Guid? AppliedAddendumId { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly ValidTo { get; set; }
    public string Currency { get; set; } = "VND";
    public string Status { get; set; } = PriceListStatusConstants.Draft;
    public bool IsReferencedByBilling { get; set; }
    public string? Notes { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string? UpdatedBy { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? EffectiveAt { get; set; }
    public DateTime? SupersededAt { get; set; }
    public int RowVersion { get; set; } = 1;

    public Customer Customer { get; set; } = null!;
    public Contract? Contract { get; set; }
    public PriceList? ParentPriceList { get; set; }
    public ICollection<PriceListItem> Items { get; set; } = new List<PriceListItem>();
}
