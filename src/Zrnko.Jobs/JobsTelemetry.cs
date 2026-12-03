using System.Diagnostics;

namespace Zrnko.Jobs;

public static class JobsTelemetry
{
    public static readonly ActivitySource Source = new("Zrnko.Jobs");
}
