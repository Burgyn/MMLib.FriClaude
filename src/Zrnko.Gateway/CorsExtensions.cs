namespace Zrnko.Gateway;

public static class CorsExtensions
{
    public const string StorefrontPolicy = "storefront";

    public static IHostApplicationBuilder AddStorefrontCors(this IHostApplicationBuilder builder)
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

        builder.Services.AddCors(options => options.AddPolicy(StorefrontPolicy, policy =>
        {
            if (origins.Length == 0)
            {
                policy.AllowAnyOrigin();
            }
            else
            {
                policy.WithOrigins(origins);
            }

            policy.AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Location");
        }));

        return builder;
    }
}
