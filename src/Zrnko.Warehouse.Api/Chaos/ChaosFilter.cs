namespace Zrnko.Warehouse.Api.Chaos;

public sealed partial class ChaosFilter(ChaosState state, ILogger<ChaosFilter> logger) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var chaos = state.Current;
        if (chaos.IsCalm)
        {
            return await next(context);
        }

        if (chaos.LatencyMs > 0)
        {
            await Task.Delay(chaos.LatencyMs, context.HttpContext.RequestAborted);
        }

        if (chaos.ShouldFail(Random.Shared.NextDouble()))
        {
            LogInjectedFailure(context.HttpContext.Request.Path);
            return TypedResults.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Sklad je dočasne nedostupný",
                detail: "Chyba bola zámerne vyvolaná chaos prepínačom.");
        }

        return await next(context);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Chaos injected a failure into {Path}")]
    private partial void LogInjectedFailure(string path);
}
