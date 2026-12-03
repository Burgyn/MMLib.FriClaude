using Microsoft.EntityFrameworkCore;
using Zrnko.Orders.Api.Domain;

namespace Zrnko.Orders.Api.Data;

public interface IOrderNumberGenerator
{
    Task<string> NextAsync(DateTimeOffset placedAt, CancellationToken cancellationToken);
}

public sealed class SqlOrderNumberGenerator(OrdersDbContext db) : IOrderNumberGenerator
{
    public async Task<string> NextAsync(DateTimeOffset placedAt, CancellationToken cancellationToken)
    {
        var values = await db.Database
            .SqlQueryRaw<long>($"SELECT NEXT VALUE FOR [{OrdersDbContext.OrderNumberSequence}] AS [Value]")
            .ToListAsync(cancellationToken);

        return OrderNumber.Format(placedAt.Year, values.Single());
    }
}
