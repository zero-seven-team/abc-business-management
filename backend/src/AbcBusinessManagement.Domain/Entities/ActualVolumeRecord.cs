using AbcBusinessManagement.Domain.Common;
using AbcBusinessManagement.Domain.Constants;

namespace AbcBusinessManagement.Domain.Entities;

public class ActualVolumeRecord : BaseEntity
{
    public string VolumeCode { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Guid ContractId { get; set; }
    public string BillingPeriod { get; set; } = string.Empty;
    public DateOnly PeriodFrom { get; set; }
    public DateOnly PeriodTo { get; set; }
    public string Status { get; set; } = ActualVolumeStatusConstants.Draft;
    public bool IsBilled { get; set; }
    public string? Notes { get; set; }
    public string? ReconciledBy { get; set; }
    public DateTime? ReconciledAt { get; set; }
    public string? LockedBy { get; set; }
    public DateTime? LockedAt { get; set; }
    public string? UnlockedBy { get; set; }
    public DateTime? UnlockedAt { get; set; }
    public string? UnlockReason { get; set; }
    public int UnlockCount { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string? UpdatedBy { get; set; }
    public int RowVersion { get; set; } = 1;

    public Customer Customer { get; set; } = null!;
    public Contract Contract { get; set; } = null!;
    public ICollection<ActualVolumeItem> Items { get; set; } = new List<ActualVolumeItem>();
}
