using CarbonAware.Infrastructure.Ingestion;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging.Abstractions;

namespace CarbonAware.Functions.Tests;

public class IngestionTimerFunctionTests
{
    private sealed class FakeRunner(Func<CancellationToken, Task<IngestionResult>> run) : IIngestionRunner
    {
        public int Calls { get; private set; }
        public CancellationToken LastToken { get; private set; }

        public Task<IngestionResult> RunAsync(CancellationToken ct = default)
        {
            Calls++;
            LastToken = ct;
            return run(ct);
        }
    }

    private static readonly IngestionResult Ok = new(DateTimeOffset.Parse("2026-12-03T12:00:00Z"), 1746, 336);

    [Fact]
    public async Task Each_timer_tick_runs_ingestion_exactly_once()
    {
        var runner = new FakeRunner(_ => Task.FromResult(Ok));
        var function = new IngestionTimerFunction(runner, NullLogger<IngestionTimerFunction>.Instance);

        await function.Run(new TimerInfo(), CancellationToken.None);

        Assert.Equal(1, runner.Calls);
    }

    [Fact]
    public async Task The_host_cancellation_token_reaches_the_runner_so_a_shutdown_stops_the_fetch()
    {
        using var cts = new CancellationTokenSource();
        var runner = new FakeRunner(_ => Task.FromResult(Ok));
        var function = new IngestionTimerFunction(runner, NullLogger<IngestionTimerFunction>.Instance);

        await function.Run(new TimerInfo(), cts.Token);

        Assert.Equal(cts.Token, runner.LastToken);
    }

    [Fact]
    public async Task A_failed_run_is_not_swallowed_so_Azure_records_the_invocation_as_failed()
    {
        // The in-process background service swallows errors to keep its loop alive. Here the platform
        // owns the schedule, and it can only show a failure (and alert on it) if the exception escapes.
        var runner = new FakeRunner(_ => throw new HttpRequestException("NESO is down"));
        var function = new IngestionTimerFunction(runner, NullLogger<IngestionTimerFunction>.Instance);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => function.Run(new TimerInfo(), CancellationToken.None));

        Assert.Equal("NESO is down", error.Message);
    }

    [Fact]
    public async Task Logs_what_was_stored_so_the_Azure_log_shows_the_run_did_something()
    {
        var logger = new ListLogger<IngestionTimerFunction>();
        var function = new IngestionTimerFunction(new FakeRunner(_ => Task.FromResult(Ok)), logger);

        await function.Run(new TimerInfo(), CancellationToken.None);

        var message = Assert.Single(logger.Messages);
        Assert.Contains("1746", message);
        Assert.Contains("336", message);
    }

    [Fact]
    public void The_schedule_comes_from_an_app_setting_so_it_can_change_without_a_redeploy()
    {
        var run = typeof(IngestionTimerFunction).GetMethod(nameof(IngestionTimerFunction.Run))!;
        var trigger = run.GetParameters()[0].GetCustomAttributes(typeof(TimerTriggerAttribute), false)
            .Cast<TimerTriggerAttribute>().Single();

        Assert.Equal("%IngestionSchedule%", trigger.Schedule);
    }
}
