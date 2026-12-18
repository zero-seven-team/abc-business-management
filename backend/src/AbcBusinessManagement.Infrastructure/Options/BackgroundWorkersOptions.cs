namespace AbcBusinessManagement.Infrastructure.Options;

public sealed class BackgroundWorkersOptions
{
    public const string SectionName = "BackgroundWorkers";

    public bool EnableOutboxWorker { get; set; } = true;
    public int OutboxPollIntervalSeconds { get; set; } = 5;
    public int OutboxBatchSize { get; set; } = 20;
    public int OutboxLeaseSeconds { get; set; } = 60;
    public int OutboxBaseRetryDelaySeconds { get; set; } = 5;
    public int OutboxMaxRetryDelaySeconds { get; set; } = 300;
    public int OutboxDefaultMaxRetries { get; set; } = 5;

    public bool EnableContractLifecycleWorker { get; set; } = true;
    public int ContractLifecyclePollIntervalMinutes { get; set; } = 60;
}
