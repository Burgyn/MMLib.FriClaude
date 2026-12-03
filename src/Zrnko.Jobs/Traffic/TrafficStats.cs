namespace Zrnko.Jobs.Traffic;

public sealed class TrafficStats
{
    private int _sessions;
    private int _ordersPlaced;
    private int _ordersRejected;
    private int _failures;

    public int Sessions => _sessions;
    public int OrdersPlaced => _ordersPlaced;
    public int OrdersRejected => _ordersRejected;
    public int Failures => _failures;

    public void SessionCompleted() => Interlocked.Increment(ref _sessions);

    public void OrderPlaced() => Interlocked.Increment(ref _ordersPlaced);

    public void OrderRejected() => Interlocked.Increment(ref _ordersRejected);

    public void Failed() => Interlocked.Increment(ref _failures);
}
