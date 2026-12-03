using Zrnko.Contracts;
using Zrnko.Loyalty.Api.Data;
using Zrnko.Loyalty.Api.Features.Accounts;
using Zrnko.Loyalty.Api.Features.Points;
using Zrnko.ServiceDefaults.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSqlServerDbContext<LoyaltyDbContext>("loyaltydb");
builder.AddEventBus()
    .AddEventHandler<OrderPlaced, OnOrderPlaced>(Topics.Orders, Subscriptions.Loyalty);

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();

app.MapGroup("/api/loyalty").MapGetAccount();

await app.MigrateDatabaseAsync<LoyaltyDbContext>();
await app.RunAsync();
