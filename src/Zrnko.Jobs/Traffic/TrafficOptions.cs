namespace Zrnko.Jobs.Traffic;

public sealed class TrafficOptions
{
    public const string SectionName = "Traffic";

    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(1);
    public int Shoppers { get; set; } = 4;
    public double OrderProbability { get; set; } = 0.3;
    public double ThinkTimeScale { get; set; } = 1.0;
}
