await tp.Test("Vypredaný tovar vráti 409 s vysvetlením.", async () =>
{
    dynamic problem = await tp.Responses["SoldOut"].GetBodyAsExpandoAsync();
    Equal(409, (int)problem.status);
    Equal("Tovar nie je na sklade", (string)problem.title);
});

await tp.Test("Neplatná objednávka vráti validačné chyby pre každé pole.", async () =>
{
    var body = await tp.Responses["Invalid"].GetBodyAsync();
    Contains("customerEmail", body);
    Contains("address.zip", body);
    Contains("lines", body);
});
