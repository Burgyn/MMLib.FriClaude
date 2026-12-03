using Microsoft.Extensions.Options;

namespace Zrnko.Warehouse.Api.Chaos;

public sealed class ChaosState(IOptions<ChaosOptions> options)
{
    private ChaosSettings _current = new(options.Value.LatencyMs, options.Value.FailureRate);

    public ChaosSettings Current => Volatile.Read(ref _current);

    public void Update(ChaosSettings settings) => Volatile.Write(ref _current, settings);
}
