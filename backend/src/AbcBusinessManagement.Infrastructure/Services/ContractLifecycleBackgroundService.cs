using AbcBusinessManagement.Application.Interfaces;
using AbcBusinessManagement.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AbcBusinessManagement.Infrastructure.Services;

public sealed class ContractLifecycleBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<BackgroundWorkersOptions> optionsAccessor,
    ILogger<ContractLifecycleBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = optionsAccessor.Value;
        if (!options.EnableContractLifecycleWorker)
        {
            logger.LogInformation("ContractLifecycleBackgroundService is disabled by configuration.");
            return;
        }

        var pollDelay = TimeSpan.FromMinutes(Math.Max(1, options.ContractLifecyclePollIntervalMinutes));
        logger.LogInformation(
            "ContractLifecycleBackgroundService started with poll interval {Minutes} minute(s).",
            pollDelay.TotalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var lifecycleService = scope.ServiceProvider.GetRequiredService<IContractLifecycleService>();
                await lifecycleService.RunAsync(asOfDate: null, isManualTrigger: false, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error while executing ContractLifecycleBackgroundService.");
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
