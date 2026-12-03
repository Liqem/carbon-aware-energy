namespace CarbonAware.Infrastructure.Ingestion;

/// <summary>
/// Something that can run one ingestion pass. An interface so the background scheduler can be
/// tested without a database or the network.
/// </summary>
public interface IIngestionRunner
{
    /// <summary>Runs one ingestion pass for the current half-hour slot.</summary>
    /// <param name="ct">Cancellation token.</param>
    Task<IngestionResult> RunAsync(CancellationToken ct = default);
}
