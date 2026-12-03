using Microsoft.EntityFrameworkCore;
using Zrnko.Invoicing.Api.Domain;

namespace Zrnko.Invoicing.Api.Data;

public interface IInvoiceNumberGenerator
{
    Task<string> NextAsync(int year, CancellationToken cancellationToken);
}

public sealed class SqlInvoiceNumberGenerator(InvoicingDbContext db) : IInvoiceNumberGenerator
{
    public async Task<string> NextAsync(int year, CancellationToken cancellationToken)
    {
        var values = await db.Database.SqlQuery<int>($"""
            MERGE [InvoiceCounters] WITH (HOLDLOCK) AS target
            USING (SELECT {year} AS [Year]) AS source ON target.[Year] = source.[Year]
            WHEN MATCHED THEN UPDATE SET [LastNumber] = target.[LastNumber] + 1
            WHEN NOT MATCHED THEN INSERT ([Year], [LastNumber]) VALUES (source.[Year], 1)
            OUTPUT inserted.[LastNumber] AS [Value];
            """).ToListAsync(cancellationToken);

        return InvoiceNumber.Format(year, values.Single());
    }
}
