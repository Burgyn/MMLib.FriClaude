using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.Hosting;

public static class DatabaseExtensions
{
    public static async Task MigrateDatabaseAsync<TContext>(
        this IHost app,
        Func<TContext, CancellationToken, Task>? seed = null,
        CancellationToken cancellationToken = default)
        where TContext : DbContext
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();

        await db.Database.MigrateAsync(cancellationToken);

        if (seed is not null)
        {
            await seed(db, cancellationToken);
        }
    }
}
