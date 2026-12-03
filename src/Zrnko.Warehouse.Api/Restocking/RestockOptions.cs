namespace Zrnko.Warehouse.Api.Restocking;

public sealed class RestockOptions
{
    public const string SectionName = "Restock";

    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(5);
    public int Threshold { get; set; } = 10;
}
