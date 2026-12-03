using Zrnko.Warehouse.Api.Chaos;

namespace Zrnko.Warehouse.Tests;

public sealed class ChaosKeyTests
{
    [Theory]
    [InlineData("local-chaos", "local-chaos", true)]
    [InlineData("local-chaos", "LOCAL-CHAOS", false)]
    [InlineData("local-chaos", null, false)]
    [InlineData("", "", false)]
    [InlineData(null, "anything", false)]
    public void Accepts_only_matching_configured_key(string? configured, string? provided, bool expected) =>
        Assert.Equal(expected, ChaosKey.IsValid(configured, provided));
}
