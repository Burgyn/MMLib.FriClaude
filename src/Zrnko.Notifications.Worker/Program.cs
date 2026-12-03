using Zrnko.Contracts;
using Zrnko.Notifications.Worker.Data;
using Zrnko.Notifications.Worker.Features.Emails;
using Zrnko.ServiceDefaults.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSqlServerDbContext<NotificationsDbContext>("notificationsdb");
builder.AddEventBus()
    .AddEventHandler<OrderPlaced, OnOrderPlaced>(Topics.Orders, Subscriptions.Notifications)
    .AddEventHandler<InvoiceIssued, OnInvoiceIssued>(Topics.Invoices, Subscriptions.Notifications);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<EmailOutbox>();

var app = builder.Build();

app.MapDefaultEndpoints();

await app.MigrateDatabaseAsync<NotificationsDbContext>();
await app.RunAsync();
