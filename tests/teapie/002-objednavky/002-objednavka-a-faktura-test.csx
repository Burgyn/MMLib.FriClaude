using System.Text.Json;

await tp.Test("Malá objednávka platí dopravu.", async () =>
{
    dynamic order = await tp.Responses["PlaceOrder"].GetBodyAsExpandoAsync();
    Equal(12.90m, (decimal)order.subtotal);
    Equal(3.90m, (decimal)order.shipping);
    Equal(16.80m, (decimal)order.total);
});

await tp.Test("K objednávke vznikla faktúra s odkazom na PDF.", async () =>
{
    dynamic invoice = await tp.Responses["InvoiceByOrder"].GetBodyAsExpandoAsync();
    StartsWith("FA-", (string)invoice.invoiceNumber);
    Equal(16.80m, (decimal)invoice.total);
    EndsWith("/pdf", (string)invoice.pdfUrl);
});

await tp.Test("Faktúra sa dá stiahnuť ako PDF.", async () =>
{
    var response = tp.Responses["InvoicePdf"];
    Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
    var bytes = await response.Content.ReadAsByteArrayAsync();
    Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
});

await tp.Test("Detail objednávky ukazuje číslo faktúry.", async () =>
{
    dynamic order = await tp.Responses["OrderDetail"].GetBodyAsExpandoAsync();
    StartsWith("FA-", (string)order.invoiceNumber);
    NotNull((string)order.invoiceUrl);
});

await tp.Test("Objednávka je v zozname objednávok zákazníka.", async () =>
{
    using var json = JsonDocument.Parse(await tp.Responses["CustomerOrders"].GetBodyAsync());
    Equal(1, json.RootElement.GetArrayLength());
});
