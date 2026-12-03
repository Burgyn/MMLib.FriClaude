using System.Globalization;
using Zrnko.Catalog.Api.Data;

namespace Zrnko.Catalog.Api.Features.Products;

public static class ProductSearch
{
    private const CompareOptions Options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
    private static readonly CompareInfo Slovak = CultureInfo.GetCultureInfo("sk-SK").CompareInfo;

    public static bool Matches(Product product, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var term = query.Trim();
        return Contains(product.Name, term)
            || Contains(product.ShortDescription, term)
            || Contains(product.Origin, term)
            || product.TastingNotes.Any(note => Contains(note, term));
    }

    private static bool Contains(string? text, string term) =>
        text is not null && Slovak.IndexOf(text, term, Options) >= 0;
}
