using System.Text.Json.Serialization;

namespace Zrnko.Warehouse.Api.Chaos;

public sealed record ChaosSettings(int LatencyMs, double FailureRate)
{
    public const int MaxLatencyMs = 30_000;

    public static ChaosSettings Calm { get; } = new(0, 0);

    [JsonIgnore]
    public bool IsCalm => LatencyMs == 0 && FailureRate == 0;

    public bool ShouldFail(double roll) => roll < FailureRate;

    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        if (LatencyMs is < 0 or > MaxLatencyMs)
        {
            errors[nameof(LatencyMs)] = [$"Latencia musí byť medzi 0 a {MaxLatencyMs} ms."];
        }

        if (FailureRate is < 0 or > 1 || double.IsNaN(FailureRate))
        {
            errors[nameof(FailureRate)] = ["Pravdepodobnosť chyby musí byť medzi 0 a 1."];
        }

        return errors;
    }
}
