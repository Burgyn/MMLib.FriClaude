using Zrnko.Gateway;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddStorefrontCors();

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver();

var app = builder.Build();

app.UseCors(CorsExtensions.StorefrontPolicy);

app.MapDefaultEndpoints();
app.MapReverseProxy();

await app.RunAsync();
