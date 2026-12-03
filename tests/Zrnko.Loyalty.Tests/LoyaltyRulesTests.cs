using Zrnko.Loyalty.Api.Domain;

namespace Zrnko.Loyalty.Tests;

public sealed class LoyaltyRulesTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.99, 0)]
    [InlineData(12.90, 12)]
    [InlineData(40.00, 40)]
    [InlineData(114.80, 114)]
    [InlineData(-5, 0)]
    public void Awards_one_point_per_whole_euro(decimal total, int expected) =>
        Assert.Equal(expected, LoyaltyRules.PointsFor(total));

    [Theory]
    [InlineData(0, "Zrnko")]
    [InlineData(99, "Zrnko")]
    [InlineData(100, "Strieborné zrnko")]
    [InlineData(499, "Strieborné zrnko")]
    [InlineData(500, "Zlaté zrnko")]
    [InlineData(5000, "Zlaté zrnko")]
    public void Assigns_tier_by_points(int points, string expected) =>
        Assert.Equal(expected, LoyaltyRules.TierFor(points));
}
