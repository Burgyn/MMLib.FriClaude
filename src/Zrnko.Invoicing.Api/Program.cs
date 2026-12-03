using Zrnko.Contracts;
using Zrnko.Invoicing.Api;
using Zrnko.Invoicing.Api.Data;
using Zrnko.Invoicing.Api.Features.Invoices;
using Zrnko.Invoicing.Api.Storage;
using Zrnko.ServiceDefaults.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSqlServerDbContext<InvoicingDbContext>("invoicingdb");
builder.AddAzureBlobServiceClient("blobs");
builder.AddEventBus()
    .AddEventHandler<OrderPlaced, OnOrderPlaced>(Topics.Orders, Subscriptions.Invoicing);

builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<InvoicingOptions>(builder.Configuration.GetSection(InvoicingOptions.SectionName));
builder.Services.AddSingleton<IInvoiceStorage, BlobInvoiceStorage>();
builder.Services.AddScoped<IInvoiceNumberGenerator, SqlInvoiceNumberGenerator>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();

app.MapGroup("/api/invoices").MapInvoices();

await app.MigrateDatabaseAsync<InvoicingDbContext>();
await app.RunAsync();
