using Zrnko.Orders.Api.Features.PlaceOrder;

namespace Zrnko.Orders.Tests;

public sealed class PlaceOrderRequestTests
{
    [Fact]
    public void Valid_request_has_no_errors() =>
        Assert.Empty(TestOrders.ValidRequest().Validate());

    [Theory]
    [InlineData("")]
    [InlineData("jana")]
    [InlineData("jana@localhost")]
    [InlineData("jana novakova@example.com")]
    public void Rejects_invalid_email(string email)
    {
        var errors = (TestOrders.ValidRequest() with { CustomerEmail = email }).Validate();

        Assert.Contains("customerEmail", errors.Keys);
    }

    [Theory]
    [InlineData("01001")]
    [InlineData("010 01")]
    public void Accepts_slovak_zip_with_or_without_space(string zip)
    {
        var request = TestOrders.ValidRequest() with { Address = new AddressRequest("Hlavná 1", "Žilina", zip) };

        Assert.Empty(request.Validate());
    }

    [Fact]
    public void Rejects_missing_address()
    {
        var errors = (TestOrders.ValidRequest() with { Address = null }).Validate();

        Assert.Contains("address.street", errors.Keys);
        Assert.Contains("address.city", errors.Keys);
        Assert.Contains("address.zip", errors.Keys);
    }

    [Fact]
    public void Rejects_empty_basket()
    {
        var errors = (TestOrders.ValidRequest() with { Lines = [] }).Validate();

        Assert.Contains("lines", errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(PlaceOrderRequest.MaxQuantity + 1)]
    public void Rejects_quantity_out_of_range(int quantity)
    {
        var errors = (TestOrders.ValidRequest() with { Lines = [new(Guid.NewGuid(), quantity)] }).Validate();

        Assert.Contains("lines[0].quantity", errors.Keys);
    }

    [Fact]
    public void Rejects_duplicate_products()
    {
        var productId = Guid.NewGuid();
        var errors = (TestOrders.ValidRequest() with { Lines = [new(productId, 1), new(productId, 2)] }).Validate();

        Assert.Contains("lines", errors.Keys);
    }
}
