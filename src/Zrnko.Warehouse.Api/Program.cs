using Zrnko.Warehouse.Api.Chaos;
using Zrnko.Warehouse.Api.Data;
using Zrnko.Warehouse.Api.Features.Reservations;
using Zrnko.Warehouse.Api.Features.Stock;
using Zrnko.Warehouse.Api.Restocking;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSqlServerDbContext<WarehouseDbContext>("warehousedb");
builder.AddChaos();

builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<RestockOptions>(builder.Configuration.GetSection(RestockOptions.SectionName));
builder.Services.AddHostedService<RestockService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();

var api = app.MapGroup("/api/warehouse");
api.MapChaos();

var guarded = api.MapGroup(string.Empty).AddEndpointFilter<ChaosFilter>();
guarded.MapGetStock();
guarded.MapCreateReservation();

await app.MigrateDatabaseAsync<WarehouseDbContext>(WarehouseSeeder.SeedAsync);
await app.RunAsync();
