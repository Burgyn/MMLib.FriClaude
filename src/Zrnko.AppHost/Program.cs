using Zrnko.Contracts;

var builder = DistributedApplication.CreateBuilder(args);

var sql = builder.AddSqlServer("sql")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithDataVolume("zrnko-sql-data");

var catalogDb = sql.AddDatabase("catalogdb");
var ordersDb = sql.AddDatabase("ordersdb");
var warehouseDb = sql.AddDatabase("warehousedb");
var loyaltyDb = sql.AddDatabase("loyaltydb");
var invoicingDb = sql.AddDatabase("invoicingdb");
var notificationsDb = sql.AddDatabase("notificationsdb");

var messaging = builder.AddAzureServiceBus("messaging").RunAsEmulator();

var ordersTopic = messaging.AddServiceBusTopic("orders-topic", Topics.Orders);
ordersTopic.AddServiceBusSubscription("orders-loyalty", Subscriptions.Loyalty);
ordersTopic.AddServiceBusSubscription("orders-invoicing", Subscriptions.Invoicing);
ordersTopic.AddServiceBusSubscription("orders-notifications", Subscriptions.Notifications);

var invoicesTopic = messaging.AddServiceBusTopic("invoices-topic", Topics.Invoices);
invoicesTopic.AddServiceBusSubscription("invoices-notifications", Subscriptions.Notifications);

var blobs = builder.AddAzureStorage("storage")
    .RunAsEmulator()
    .AddBlobs("blobs");

var warehouse = builder.AddProject<Projects.Zrnko_Warehouse_Api>("warehouse")
    .WithReference(warehouseDb).WaitFor(warehouseDb)
    .WithEnvironment("Chaos__Key", "local-chaos");

var catalog = builder.AddProject<Projects.Zrnko_Catalog_Api>("catalog")
    .WithReference(catalogDb).WaitFor(catalogDb)
    .WithReference(blobs).WaitFor(blobs)
    .WithReference(warehouse);

var invoicing = builder.AddProject<Projects.Zrnko_Invoicing_Api>("invoicing")
    .WithReference(invoicingDb).WaitFor(invoicingDb)
    .WithReference(blobs).WaitFor(blobs)
    .WithReference(messaging).WaitFor(messaging);

var orders = builder.AddProject<Projects.Zrnko_Orders_Api>("orders")
    .WithReference(ordersDb).WaitFor(ordersDb)
    .WithReference(messaging).WaitFor(messaging)
    .WithReference(catalog)
    .WithReference(warehouse)
    .WithReference(invoicing);

var loyalty = builder.AddProject<Projects.Zrnko_Loyalty_Api>("loyalty")
    .WithReference(loyaltyDb).WaitFor(loyaltyDb)
    .WithReference(messaging).WaitFor(messaging);

builder.AddProject<Projects.Zrnko_Notifications_Worker>("notifications")
    .WithReference(notificationsDb).WaitFor(notificationsDb)
    .WithReference(messaging).WaitFor(messaging);

var gateway = builder.AddProject<Projects.Zrnko_Gateway>("gateway")
    .WithEndpoint("http", endpoint => endpoint.Port = 5100)
    .WithExternalHttpEndpoints()
    .WithEnvironment("Cors__AllowedOrigins__0", "http://localhost:4200")
    .WithReference(catalog)
    .WithReference(orders)
    .WithReference(warehouse)
    .WithReference(loyalty)
    .WithReference(invoicing);

invoicing.WithEnvironment("Invoicing__PublicBaseUrl", gateway.GetEndpoint("http"));

builder.AddProject<Projects.Zrnko_Jobs>("jobs")
    .WithArgs("traffic")
    .WithReference(gateway)
    .WithReference(blobs)
    .WithExplicitStart();

builder.AddProject<Projects.Zrnko_Jobs>("daily-report")
    .WithArgs("daily-report")
    .WithReference(gateway)
    .WithReference(blobs)
    .WithExplicitStart();

var storefrontDirectory = Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "..", "storefront"));
if (File.Exists(Path.Combine(storefrontDirectory, "package.json")))
{
    builder.AddJavaScriptApp("storefront", storefrontDirectory, "start:aspire")
        .WithHttpEndpoint(port: 4200, env: "PORT", isProxied: false)
        .WithExternalHttpEndpoints()
        .WithReference(gateway)
        .WithEnvironment("GATEWAY_URL", gateway.GetEndpoint("http"))
        .WaitFor(gateway);
}

builder.Build().Run();
