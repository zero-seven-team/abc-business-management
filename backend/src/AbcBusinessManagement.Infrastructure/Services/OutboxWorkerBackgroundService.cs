using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class OutboxWorkerBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<BackgroundWorkersOptions> optionsAccessor,
    ILogger<OutboxWorkerBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = optionsAccessor.Value;
        if (!options.EnableOutboxWorker)
        {
            logger.LogInformation("OutboxWorkerBackgroundService is disabled by configuration.");
            return;
        }

        var pollDelay = TimeSpan.FromSeconds(Math.Max(1, options.OutboxPollIntervalSeconds));
        logger.LogInformation("OutboxWorkerBackgroundService started with poll interval {IntervalSeconds}s.", pollDelay.TotalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
                var result = await processor.ProcessPendingBatchAsync(stoppingToken);

                if (result.ClaimedCount > 0)
                {
                    logger.LogInformation(
                        "Outbox batch completed: claimed={Claimed}, processed={Processed}, retried={Retried}, failed={Failed}",
                        result.ClaimedCount,
                        result.ProcessedCount,
                        result.RetriedCount,
                        result.FailedCount);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error while polling outbox events.");
            }

            try
            {
                await Task.Delay(pollDelay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
