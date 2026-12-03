using Zrnko.Catalog.Api.Data;
using Zrnko.Catalog.Api.Features.Categories;
using Zrnko.Catalog.Api.Features.Products;
using Zrnko.Catalog.Api.Images;
using Zrnko.Catalog.Api.Stock;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddSqlServerDbContext<CatalogDbContext>("catalogdb");
builder.AddAzureBlobServiceClient("blobs");

builder.Services.AddOpenApi();
builder.Services.AddSingleton<ProductImages>();
builder.Services.AddHostedService<ProductImageUploader>();
builder.Services.AddHttpClient<WarehouseClient>(client => client.BaseAddress = new Uri("https+http://warehouse"));

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();

app.MapGroup("/api/catalog")
    .MapListCategories()
    .MapListProducts()
    .MapGetProduct();

await app.MigrateDatabaseAsync<CatalogDbContext>(CatalogSeeder.SeedAsync);
await app.RunAsync();
