using System.Text;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Zrnko.Jobs.Api;

namespace Zrnko.Jobs.Reports;

public sealed partial class DailyReportJob(
    ZrnkoApiClient api,
    BlobServiceClient blobs,
    TimeProvider time,
    IConfiguration configuration,
    ILogger<DailyReportJob> logger) : IJob
{
    public const string ContainerName = "reports";

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var date = configuration.GetValue<DateOnly?>("Report:Date")
                   ?? DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime).AddDays(-1);

        var sales = await api.GetSalesAsync(date, cancellationToken);
        var csv = SalesCsv.Build(date, sales);

        var container = blobs.GetBlobContainerClient(ContainerName);
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var blobName = $"sales/{date:yyyy}/{date:MM}/zrnko-trzby-{date:yyyy-MM-dd}.csv";
        await container.GetBlobClient(blobName).UploadAsync(
            new BinaryData(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray()),
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = "text/csv; charset=utf-8" } },
            cancellationToken);

        LogReportUploaded(date, sales.Count, sales.Sum(s => s.Total), blobName);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sales report for {Date}: {Orders} orders, {Revenue} EUR, uploaded to {BlobName}")]
    private partial void LogReportUploaded(DateOnly date, int orders, decimal revenue, string blobName);
}
