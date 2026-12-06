using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Azure.Storage.Sas;
using EducationPlatform.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Storage;

/// <summary>Azure Blob Storage (spec 012 FR-001, research R2).</summary>
public sealed class AzureBlobFileStorage(IOptions<StorageOptions> options, TimeProvider timeProvider) : IFileStorage
{
    private readonly BlobContainerClient container = new(
        options.Value.AzureBlob.ConnectionString,
        options.Value.AzureBlob.Container);

    public async Task PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        await container.GetBlobClient(key).UploadAsync(
            content,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } },
            cancellationToken);
    }

    public async Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            var response = await container.GetBlobClient(key).DownloadStreamingAsync(cancellationToken: cancellationToken);
            return response.Value.Content;
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            throw new FileNotFoundException("The stored object does not exist.", key, exception);
        }
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        await container.GetBlobClient(key).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    public SignedUrl GetReadUrl(string key, string downloadFileName, string contentType, TimeSpan lifetime)
    {
        var blob = container.GetBlobClient(key);
        if (!blob.CanGenerateSasUri)
        {
            throw new InvalidOperationException(
                "Storage:AzureBlob:ConnectionString must contain an account key to sign download links.");
        }

        var expiresAt = timeProvider.GetUtcNow().Add(lifetime);
        var sas = new BlobSasBuilder(BlobSasPermissions.Read, expiresAt)
        {
            BlobContainerName = container.Name,
            BlobName = key,
            Resource = "b",
            ContentDisposition = ContentDispositions.Attachment(downloadFileName),
            ContentType = contentType
        };

        return new SignedUrl(blob.GenerateSasUri(sas), expiresAt);
    }

    public SignedUrl GetStreamUrl(string key, string contentType, TimeSpan lifetime)
    {
        var blob = container.GetBlobClient(key);
        if (!blob.CanGenerateSasUri)
        {
            throw new InvalidOperationException(
                "Storage:AzureBlob:ConnectionString must contain an account key to sign stream links.");
        }

        var expiresAt = timeProvider.GetUtcNow().Add(lifetime);
        var sas = new BlobSasBuilder(BlobSasPermissions.Read, expiresAt)
        {
            BlobContainerName = container.Name,
            BlobName = key,
            Resource = "b",
            ContentType = contentType
        };

        return new SignedUrl(blob.GenerateSasUri(sas), expiresAt);
    }

    public async Task DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken)
    {
        StoragePrefixes.Require(prefix);

        await foreach (var item in container.GetBlobsAsync(
                           new GetBlobsOptions { Prefix = prefix },
                           cancellationToken))
        {
            await container.GetBlobClient(item.Name).DeleteIfExistsAsync(cancellationToken: cancellationToken);
        }
    }

    /// <summary>Creates the container when missing (Development, <c>Storage:CreateBucketOnStartup</c>).</summary>
    public Task EnsureContainerAsync(CancellationToken cancellationToken) =>
        container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

    /// <summary>
    /// Lets <paramref name="origins"/> read blobs from the browser (spec 013 research R7). CORS is a setting
    /// of the whole storage account's Blob service.
    /// </summary>
    public async Task ApplyCorsAsync(IReadOnlyList<string> origins, CancellationToken cancellationToken)
    {
        var service = container.GetParentBlobServiceClient();
        BlobServiceProperties properties = await service.GetPropertiesAsync(cancellationToken);
        properties.Cors =
        [
            new BlobCorsRule
            {
                AllowedOrigins = string.Join(',', origins),
                AllowedMethods = "GET,HEAD",
                AllowedHeaders = "Range",
                ExposedHeaders = "*",
                MaxAgeInSeconds = StorageCors.MaxAgeSeconds
            }
        ];
        await service.SetPropertiesAsync(properties, cancellationToken);
    }

    /// <summary>A cheap call that fails when storage can't be reached (health check).</summary>
    public Task PingAsync(CancellationToken cancellationToken) =>
        container.GetPropertiesAsync(cancellationToken: cancellationToken);
}
