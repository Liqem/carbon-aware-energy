using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CarbonAware.Infrastructure.Ingestion;

/// <summary>
/// Runs ingestion on a timer while the API process is alive. Off unless configured, because on
/// hosting that sleeps when idle (such as the Azure free tier) an external scheduler calling
/// <c>POST /api/ingest</c> is the reliable choice (ADR 0004). It exists so data accumulates on a
/// developer machine or an always-on host without any extra infrastructure.
/// </summary>
/// <remarks>
/// The interval should be shorter than the 30 minute slot. Overlapping runs are harmless because
/// ingestion is idempotent per slot, and a shorter interval means a missed fetch is retried soon.
/// </remarks>
public sealed class IngestionBackgroundService(
    IServiceScopeFactory scopes,
    TimeSpan interval,
    ILogger<IngestionBackgroundService>? logger = null) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(interval);
        try
        {
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            // A new scope per run, because the database context is scoped and must not live for days.
            using var scope = scopes.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<IIngestionRunner>().RunAsync(ct);
            logger?.LogInformation(
                "Ingestion for slot {Slot}: {Snapshots} snapshots added, {Actuals} actuals updated",
                result.Slot, result.SnapshotsAdded, result.ActualsUpserted);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Swallow and carry on: one failed fetch must not stop the schedule.
            logger?.LogError(ex, "Ingestion run failed; will retry at the next interval");
        }
    }
}
