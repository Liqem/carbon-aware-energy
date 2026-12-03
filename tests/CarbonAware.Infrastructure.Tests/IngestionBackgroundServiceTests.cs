using CarbonAware.Infrastructure.Ingestion;
using Microsoft.Extensions.DependencyInjection;

namespace CarbonAware.Infrastructure.Tests;

public class IngestionBackgroundServiceTests
{
    [Fact]
    public async Task RunsImmediatelyAndThenOnEveryInterval()
    {
        var runner = new CountingRunner();
        using var provider = Build(runner);
        var service = new IngestionBackgroundService(provider.GetRequiredService<IServiceScopeFactory>(), TimeSpan.FromMilliseconds(20));

        await service.StartAsync(CancellationToken.None);
        await WaitUntil(() => runner.Calls >= 3);
        await service.StopAsync(CancellationToken.None);

        Assert.True(runner.Calls >= 3);
    }

    [Fact]
    public async Task KeepsRunningAfterARunFails()
    {
        // One bad fetch (the API is down for a minute) must not stop ingestion for good.
        var runner = new CountingRunner { FailFirst = true };
        using var provider = Build(runner);
        var service = new IngestionBackgroundService(provider.GetRequiredService<IServiceScopeFactory>(), TimeSpan.FromMilliseconds(20));

        await service.StartAsync(CancellationToken.None);
        await WaitUntil(() => runner.Calls >= 2);
        await service.StopAsync(CancellationToken.None);

        Assert.True(runner.Calls >= 2);
    }

    [Fact]
    public async Task StopsPromptlyWhenTheHostShutsDown()
    {
        var runner = new CountingRunner();
        using var provider = Build(runner);
        var service = new IngestionBackgroundService(provider.GetRequiredService<IServiceScopeFactory>(), TimeSpan.FromHours(1));

        await service.StartAsync(CancellationToken.None);
        await WaitUntil(() => runner.Calls >= 1);
        var stopping = service.StopAsync(CancellationToken.None);

        Assert.Same(stopping, await Task.WhenAny(stopping, Task.Delay(TimeSpan.FromSeconds(5))));
    }

    private static ServiceProvider Build(CountingRunner runner) =>
        new ServiceCollection().AddScoped<IIngestionRunner>(_ => runner).BuildServiceProvider();

    private static async Task WaitUntil(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }
    }

    private sealed class CountingRunner : IIngestionRunner
    {
        private int _calls;
        public int Calls => _calls;
        public bool FailFirst { get; init; }

        public Task<IngestionResult> RunAsync(CancellationToken ct = default)
        {
            var n = Interlocked.Increment(ref _calls);
            if (FailFirst && n == 1)
            {
                throw new InvalidOperationException("simulated failure");
            }

            return Task.FromResult(new IngestionResult(DateTimeOffset.UtcNow, 0, 0));
        }
    }
}
