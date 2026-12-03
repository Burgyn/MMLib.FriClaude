namespace Zrnko.Jobs.Api;

public sealed record Category(Guid Id, string Slug, string Name);

public sealed record Product(Guid Id, string Slug, string Name, decimal Price, string CategorySlug, bool InStock);

public sealed record Address(string Street, string City, string Zip);

public sealed record OrderLineRequest(Guid ProductId, int Quantity);

public sealed record PlaceOrderRequest(string CustomerEmail, string CustomerName, Address Address, IReadOnlyList<OrderLineRequest> Lines);

public sealed record PlacedOrder(Guid Id, string OrderNumber, decimal Total);

public sealed record LoyaltyAccount(string Email, int Points, string Tier);

public sealed record Sale(string OrderNumber, DateTimeOffset PlacedAt, string CustomerEmail, int ItemCount, decimal Subtotal, decimal Shipping, decimal Total);
