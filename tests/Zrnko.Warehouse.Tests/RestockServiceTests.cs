using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Zrnko.Warehouse.Api.Restocking;

namespace Zrnko.Warehouse.Tests;

public sealed class RestockServiceTests
{
    // Pri škálovaní na nulu replika často nežije ani jeden interval, preto sa sklad dopĺňa hneď po štarte.
    [Fact]
    public async Task Restocks_right_after_start_without_waiting_for_the_interval()
    {
        var scopes = new CountingScopeFactory();
        var service = new RestockService(
            scopes,
            Options.Create(new RestockOptions { Interval = TimeSpan.FromMinutes(5) }),
            new FakeTimeProvider(),
            NullLogger<RestockService>.Instance);

        await service.StartAsync(TestContext.Current.CancellationToken);
        await scopes.FirstScope.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        await service.StopAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, scopes.Created);
    }

    private sealed class CountingScopeFactory : IServiceScopeFactory
    {
        public TaskCompletionSource FirstScope { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Created { get; private set; }

        public IServiceScope CreateScope()
        {
            Created++;
            FirstScope.TrySetResult();
            // Bez databázy - zlyhanie RestockService zaloguje a čaká na ďalší interval.
            throw new InvalidOperationException("No database in this test");
        }
    }
}
