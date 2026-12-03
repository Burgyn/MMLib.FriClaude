await tp.Test("Detail produktu obsahuje dlhý popis a chuťové tóny.", async () =>
{
    dynamic product = await tp.Responses["Detail"].GetBodyAsExpandoAsync();
    Equal("Etiópia Yirgacheffe", (string)product.name);
    Equal("ZR-FIL-001", (string)product.sku);
    Equal("Svetlé", (string)product.roastLevel);
    True(((string)product.description).Length > 100);
});

await tp.Test("Neexistujúci produkt vráti ProblemDetails.", async () =>
{
    dynamic problem = await tp.Responses["Missing"].GetBodyAsExpandoAsync();
    Equal(404, (int)problem.status);
});
