using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace Zrnko.Jobs.Traffic;

public sealed partial class TrafficJob(
    IServiceProvider services,
    TrafficStats stats,
    IOptions<TrafficOptions> options,
    ILogger<TrafficJob> logger) : IJob
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        LogStarting(settings.Shoppers, settings.Duration);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(settings.Duration);

        var shoppers = Enumerable.Range(1, settings.Shoppers).Select(_ => ShopUntilClosingAsync(deadline.Token));
        await Task.WhenAll(shoppers);

        LogFinished(stats.Sessions, stats.OrdersPlaced, stats.OrdersRejected, stats.Failures);
    }

    private async Task ShopUntilClosingAsync(CancellationToken closing)
    {
        while (!closing.IsCancellationRequested)
        {
            using var activity = JobsTelemetry.Source.StartActivity("Shopper session", ActivityKind.Internal);

            try
            {
                await services.GetRequiredService<ShopperSession>().RunAsync(closing);
            }
            catch (OperationCanceledException) when (closing.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception) when (exception is HttpRequestException or Polly.ExecutionRejectedException)
            {
                activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
                stats.Failed();
                LogSessionFailed(exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Opening the shop for {Shoppers} shoppers for {Duration}")]
    private partial void LogStarting(int shoppers, TimeSpan duration);

    [LoggerMessage(Level = LogLevel.Information, Message = "Shop closed: {Sessions} sessions, {Placed} orders placed, {Rejected} rejected, {Failures} failed sessions")]
    private partial void LogFinished(int sessions, int placed, int rejected, int failures);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Shopper session failed")]
    private partial void LogSessionFailed(Exception exception);
}
