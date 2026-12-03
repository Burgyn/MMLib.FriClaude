using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace Zrnko.Warehouse.Api.Chaos;

public static class ChaosEndpoints
{
    public static IEndpointRouteBuilder MapChaos(this IEndpointRouteBuilder api)
    {
        api.MapGet("/chaos", (ChaosState state) => TypedResults.Ok(state.Current)).WithTags("Chaos");
        api.MapPut("/chaos", UpdateChaos).WithTags("Chaos");

        return api;
    }

    private static Results<Ok<ChaosSettings>, UnauthorizedHttpResult, ValidationProblem> UpdateChaos(
        ChaosSettings settings,
        HttpRequest request,
        ChaosState state,
        IOptions<ChaosOptions> options)
    {
        if (!ChaosKey.IsValid(options.Value.Key, request.Headers[ChaosKey.HeaderName]))
        {
            return TypedResults.Unauthorized();
        }

        var errors = settings.Validate();
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        state.Update(settings);
        return TypedResults.Ok(settings);
    }
}
