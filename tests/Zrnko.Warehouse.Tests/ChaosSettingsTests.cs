using Zrnko.Warehouse.Api.Chaos;

namespace Zrnko.Warehouse.Tests;

public sealed class ChaosSettingsTests
{
    [Fact]
    public void Calm_settings_never_fail()
    {
        Assert.True(ChaosSettings.Calm.IsCalm);
        Assert.False(ChaosSettings.Calm.ShouldFail(0));
    }

    [Theory]
    [InlineData(0.5, 0.49, true)]
    [InlineData(0.5, 0.5, false)]
    [InlineData(1.0, 0.999, true)]
    [InlineData(0.0, 0.0, false)]
    public void Fails_when_roll_is_below_failure_rate(double failureRate, double roll, bool expected) =>
        Assert.Equal(expected, new ChaosSettings(0, failureRate).ShouldFail(roll));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2_000, 0.3)]
    [InlineData(ChaosSettings.MaxLatencyMs, 1)]
    public void Accepts_valid_settings(int latencyMs, double failureRate) =>
        Assert.Empty(new ChaosSettings(latencyMs, failureRate).Validate());

    [Theory]
    [InlineData(-1, 0, "LatencyMs")]
    [InlineData(ChaosSettings.MaxLatencyMs + 1, 0, "LatencyMs")]
    [InlineData(0, -0.1, "FailureRate")]
    [InlineData(0, 1.1, "FailureRate")]
    [InlineData(0, double.NaN, "FailureRate")]
    public void Rejects_out_of_range_settings(int latencyMs, double failureRate, string field) =>
        Assert.Contains(field, new ChaosSettings(latencyMs, failureRate).Validate().Keys);
}
