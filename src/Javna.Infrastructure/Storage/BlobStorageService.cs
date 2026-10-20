using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Javna.Application.Abstractions;
using Javna.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace Javna.Infrastructure.Storage;

public sealed class BlobStorageService(BlobServiceClient serviceClient, IOptions<BlobStorageOptions> options) : IBlobStorageService
{
    private readonly BlobContainerClient _container = serviceClient.GetBlobContainerClient(options.Value.ContainerName);

    public async Task<Uri> UploadAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        var safeName = Path.GetFileName(fileName).Replace(' ', '_');
        var blobName = $"{DateTime.UtcNow:yyyy/MM/dd}/{Guid.NewGuid():N}-{safeName}";
        var blob = _container.GetBlobClient(blobName);

        if (content.CanSeek) content.Position = 0;

        await blob.UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
            Metadata = new Dictionary<string, string> { ["originalFileName"] = safeName }
        }, cancellationToken);

        return blob.Uri;
    }

    public async Task<Uri> GetReadUriAsync(string blobName, TimeSpan validFor, CancellationToken cancellationToken = default)
    {
        var blob = _container.GetBlobClient(blobName);
        if (!await blob.ExistsAsync(cancellationToken))
            throw new FileNotFoundException($"Blob '{blobName}' does not exist.");

        return blob.CanGenerateSasUri
            ? blob.GenerateSasUri(BlobSasPermissions.Read, DateTimeOffset.UtcNow.Add(validFor))
            : blob.Uri;
    }

    public Task EnsureContainerAsync(CancellationToken cancellationToken) =>
        _container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
}
