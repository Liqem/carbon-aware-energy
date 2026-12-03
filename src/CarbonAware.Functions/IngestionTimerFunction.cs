using CarbonAware.Infrastructure.Ingestion;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CarbonAware.Functions;

/// <summary>
/// Runs ingestion on a schedule. Azure Functions owns the timer, so the job runs on time even when the
/// web app is asleep on the free plan (ADR 0004, ADR 0008).
/// </summary>
public sealed class IngestionTimerFunction(IIngestionRunner runner, ILogger<IngestionTimerFunction> logger)
{
    /// <summary>Runs one ingestion pass.</summary>
    /// <param name="timer">Timer details from the platform. Not needed: ingestion works out its own time slot.</param>
    /// <param name="ct">Cancelled when the host shuts down.</param>
    [Function("IngestForecasts")]
    public async Task Run([TimerTrigger("%IngestionSchedule%")] TimerInfo timer, CancellationToken ct)
    {
        // No try/catch on purpose. If the fetch fails, the exception must escape so Azure marks the run as
        // failed and it shows up in the logs and alerts. The next tick retries, and ingestion is idempotent.
        var result = await runner.RunAsync(ct);

        logger.LogInformation(
            "Ingestion for slot {Slot}: {Snapshots} snapshots added, {Actuals} actuals updated",
            result.Slot, result.SnapshotsAdded, result.ActualsUpserted);
    }
}
