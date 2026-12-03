await tp.Test("Objednávka má číslo, stav a cenu z katalógu.", async () =>
{
    dynamic order = await tp.Responses["PlaceOrder"].GetBodyAsExpandoAsync();
    StartsWith("ZR-", (string)order.orderNumber);
    Equal("Placed", (string)order.status);
    Equal(114.80m, (decimal)order.total);
    Equal(tp.GetVariable<string>("CustomerEmail"), (string)order.customerEmail);
});

await tp.Test("Za objednávku pribudli vernostné body.", async () =>
{
    dynamic account = await tp.Response.GetBodyAsExpandoAsync();
    Equal(114, (int)account.points);
    Equal("Strieborné zrnko", (string)account.tier);
});
