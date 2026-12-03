namespace Zrnko.Catalog.Api.Data;

public sealed class Product
{
    public Guid Id { get; init; }
    public required string Sku { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required string ShortDescription { get; init; }
    public required string Description { get; init; }
    public decimal Price { get; init; }
    public Guid CategoryId { get; init; }
    public Category? Category { get; init; }
    public string? Origin { get; init; }
    public string? RoastLevel { get; init; }
    public List<string> TastingNotes { get; init; } = [];
    public int? WeightGrams { get; init; }
    public required string ImageFileName { get; init; }
}
