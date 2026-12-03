using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Zrnko.Invoicing.Api.Storage;

public interface IInvoiceStorage
{
    Task SaveAsync(string blobName, byte[] pdf, CancellationToken cancellationToken);

    Task<Stream?> OpenAsync(string blobName, CancellationToken cancellationToken);
}

public sealed class BlobInvoiceStorage(BlobServiceClient blobs) : IInvoiceStorage
{
    public const string ContainerName = "invoices";

    private readonly BlobContainerClient _container = blobs.GetBlobContainerClient(ContainerName);

    public async Task SaveAsync(string blobName, byte[] pdf, CancellationToken cancellationToken)
    {
        await _container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await _container.GetBlobClient(blobName).UploadAsync(
            new BinaryData(pdf),
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = "application/pdf" } },
            cancellationToken);
    }

    public async Task<Stream?> OpenAsync(string blobName, CancellationToken cancellationToken)
    {
        var blob = _container.GetBlobClient(blobName);
        if (!await blob.ExistsAsync(cancellationToken))
        {
            return null;
        }

        return await blob.OpenReadAsync(cancellationToken: cancellationToken);
    }
}
