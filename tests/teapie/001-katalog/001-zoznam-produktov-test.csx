using System.Text.Json;

await tp.Test("Katalóg má štyri kategórie v správnom poradí.", async () =>
{
    using var json = JsonDocument.Parse(await tp.Responses["Categories"].GetBodyAsync());
    var slugs = json.RootElement.EnumerateArray().Select(c => c.GetProperty("slug").GetString()).ToList();
    Equal(new[] { "zrnkova-kava", "filtrovana", "caj", "pomocky" }, slugs);
});

await tp.Test("Zoznam obsahuje 16 produktov s cenou, obrázkom a stavom skladu.", async () =>
{
    using var json = JsonDocument.Parse(await tp.Responses["AllProducts"].GetBodyAsync());
    var products = json.RootElement.EnumerateArray().ToList();

    Equal(16, products.Count);
    All(products, p =>
    {
        True(p.GetProperty("price").GetDecimal() > 0);
        StartsWith("http", p.GetProperty("imageUrl").GetString());
        Equal(JsonValueKind.Array, p.GetProperty("tastingNotes").ValueKind);
        Contains(p.GetProperty("inStock").ValueKind, new[] { JsonValueKind.True, JsonValueKind.False });
    });
});

await tp.Test("Limitovaná Geisha je vypredaná.", async () =>
{
    using var json = JsonDocument.Parse(await tp.Responses["AllProducts"].GetBodyAsync());
    var geisha = json.RootElement.EnumerateArray().Single(p => p.GetProperty("slug").GetString() == "panama-geisha");
    False(geisha.GetProperty("inStock").GetBoolean());
});

await tp.Test("Filter podľa kategórie vráti len filtrované kávy.", async () =>
{
    using var json = JsonDocument.Parse(await tp.Responses["FilterCoffee"].GetBodyAsync());
    var products = json.RootElement.EnumerateArray().ToList();
    Equal(4, products.Count);
    All(products, p => Equal("filtrovana", p.GetProperty("categorySlug").GetString()));
});

await tp.Test("Vyhľadávanie ignoruje diakritiku.", async () =>
{
    using var json = JsonDocument.Parse(await tp.Responses["Search"].GetBodyAsync());
    Contains(json.RootElement.EnumerateArray(), p => p.GetProperty("slug").GetString() == "etiopia-yirgacheffe");
});
