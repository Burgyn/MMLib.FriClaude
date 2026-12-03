namespace Zrnko.Catalog.Api.Data;

public sealed class Category
{
    public Guid Id { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public int SortOrder { get; init; }
}
