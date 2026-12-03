namespace Zrnko.Jobs;

public interface IJob
{
    Task RunAsync(CancellationToken cancellationToken);
}
