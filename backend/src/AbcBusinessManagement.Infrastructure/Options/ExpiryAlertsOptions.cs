namespace AbcBusinessManagement.Infrastructure.Options;

public sealed class ExpiryAlertsOptions
{
    public const string SectionName = "ExpiryAlerts";

    public int[] ThresholdDays { get; set; } = [30, 15, 7];
}
