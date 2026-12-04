using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Zrnko.Warehouse.Api.Data;

namespace Zrnko.Warehouse.Api.Restocking;

public sealed partial class RestockService(
    IServiceScopeFactory scopeFactory,
    IOptions<RestockOptions> options,
    TimeProvider time,
    ILogger<RestockService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // V Azure appka škáluje na nulu a replika často nežije ani jeden interval,
        // preto sa sklad doplní hneď po štarte a potom pravidelne.
        await RestockSafelyAsync(stoppingToken);

        using var timer = new PeriodicTimer(options.Value.Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RestockSafelyAsync(stoppingToken);
        }
    }

    private async Task RestockSafelyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await RestockAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRestockFailed(exception);
        }
    }

    private async Task RestockAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WarehouseDbContext>();
        var threshold = options.Value.Threshold;

        var restocked = await db.Stock
            .Where(s => s.Available < threshold && s.RestockLevel > s.Available)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Available, x => x.RestockLevel), cancellationToken);

        if (restocked > 0)
        {
            LogRestocked(restocked);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Restocked {Count} products from the roastery")]
    private partial void LogRestocked(int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "Restocking failed")]
    private partial void LogRestockFailed(Exception exception);
}
