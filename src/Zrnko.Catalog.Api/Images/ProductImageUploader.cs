using System.Security.Cryptography;
using Azure;
using Azure.Storage.Blobs.Models;

namespace Zrnko.Catalog.Api.Images;

public sealed partial class ProductImageUploader(
    ProductImages images,
    IWebHostEnvironment environment,
    ILogger<ProductImageUploader> logger) : BackgroundService
{
    private const string SeedImagesFolder = "SeedImages";
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await UploadAsync(stoppingToken);
                return;
            }
            catch (RequestFailedException exception)
            {
                LogUploadFailed(exception, RetryDelay);
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private async Task UploadAsync(CancellationToken cancellationToken)
    {
        await EnsureContainerAsync(cancellationToken);

        var folder = Path.Combine(environment.ContentRootPath, SeedImagesFolder);
        var uploaded = 0;

        foreach (var path in Directory.EnumerateFiles(folder, "*.svg"))
        {
            if (await UploadIfChangedAsync(path, cancellationToken))
            {
                uploaded++;
            }
        }

        LogImagesSynchronized(uploaded);
    }

    private async Task EnsureContainerAsync(CancellationToken cancellationToken)
    {
        try
        {
            await images.Container.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);
        }
        catch (RequestFailedException exception) when (exception.ErrorCode == "PublicAccessNotPermitted")
        {
            LogPublicAccessDenied();
            await images.Container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        }
    }

    private async Task<bool> UploadIfChangedAsync(string path, CancellationToken cancellationToken)
    {
        var content = await File.ReadAllBytesAsync(path, cancellationToken);
        var hash = MD5.HashData(content);
        var blob = images.Container.GetBlobClient(Path.GetFileName(path));

        if (await blob.ExistsAsync(cancellationToken))
        {
            var properties = await blob.GetPropertiesAsync(cancellationToken: cancellationToken);
            if (properties.Value.ContentHash.AsSpan().SequenceEqual(hash))
            {
                return false;
            }
        }

        await blob.UploadAsync(new BinaryData(content), new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders
            {
                ContentType = "image/svg+xml",
                ContentHash = hash,
                CacheControl = "public, max-age=86400",
            },
        }, cancellationToken);

        return true;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Product images synchronized, {Count} uploaded")]
    private partial void LogImagesSynchronized(int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Product image upload failed, retrying in {Delay}")]
    private partial void LogUploadFailed(Exception exception, TimeSpan delay);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Storage account does not allow public blob access, product images will not be publicly readable")]
    private partial void LogPublicAccessDenied();
}
