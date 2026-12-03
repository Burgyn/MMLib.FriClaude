using Zrnko.Orders.Api.Clients;
using Zrnko.Orders.Api.Data;
using Zrnko.Orders.Api.Features.GetOrder;
using Zrnko.Orders.Api.Features.ListOrders;
using Zrnko.Orders.Api.Features.PlaceOrder;
using Zrnko.Orders.Api.Features.Sales;
using Zrnko.ServiceDefaults.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSqlServerDbContext<OrdersDbContext>("ordersdb");
builder.AddEventBus();

builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(client => client.BaseAddress = new Uri("https+http://catalog"));
builder.Services.AddHttpClient<IWarehouseClient, WarehouseClient>(client => client.BaseAddress = new Uri("https+http://warehouse"));
builder.Services.AddHttpClient<InvoicingClient>(client => client.BaseAddress = new Uri("https+http://invoicing"));

builder.Services.AddScoped<IOrderNumberGenerator, SqlOrderNumberGenerator>();
builder.Services.AddScoped<PlaceOrderHandler>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();

app.MapGroup("/api/orders")
    .MapPlaceOrder()
    .MapGetOrder()
    .MapListOrders()
    .MapDailySales();

await app.MigrateDatabaseAsync<OrdersDbContext>();
await app.RunAsync();
