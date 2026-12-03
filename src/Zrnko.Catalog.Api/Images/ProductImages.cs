using Azure.Storage.Blobs;

namespace Zrnko.Catalog.Api.Images;

public sealed class ProductImages(BlobServiceClient blobs)
{
    public const string ContainerName = "products";

    private readonly BlobContainerClient _container = blobs.GetBlobContainerClient(ContainerName);

    public BlobContainerClient Container => _container;

    public string UrlFor(string fileName) => _container.GetBlobClient(fileName).Uri.ToString();
}
