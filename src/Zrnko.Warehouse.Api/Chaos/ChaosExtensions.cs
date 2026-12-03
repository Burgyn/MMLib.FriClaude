namespace Zrnko.Warehouse.Api.Chaos;

public static class ChaosExtensions
{
    public static IHostApplicationBuilder AddChaos(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<ChaosOptions>(builder.Configuration.GetSection(ChaosOptions.SectionName));
        builder.Services.AddSingleton<ChaosState>();

        return builder;
    }
}
