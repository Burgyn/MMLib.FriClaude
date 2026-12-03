namespace Zrnko.Warehouse.Api.Chaos;

public sealed class ChaosOptions
{
    public const string SectionName = "Chaos";

    public string Key { get; set; } = string.Empty;
    public int LatencyMs { get; set; }
    public double FailureRate { get; set; }
}
