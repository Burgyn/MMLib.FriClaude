namespace Zrnko.Orders.Api.Domain;

public sealed record OrderItem(Guid ProductId, string Sku, string Name, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}
