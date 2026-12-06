using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using EducationPlatform.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Storage;

/// <summary>S3-compatible servers such as RustFS, and AWS S3 (spec 012 FR-001, research R2).</summary>
public sealed class S3FileStorage : IFileStorage, IDisposable
{
    private readonly AmazonS3Client client;
    private readonly AmazonS3Client signingClient;
    private readonly string bucket;
    private readonly string region;
    private readonly Protocol publicProtocol;
    private readonly TimeProvider timeProvider;

    public S3FileStorage(IOptions<StorageOptions> options, TimeProvider timeProvider)
    {
        var s3 = options.Value.S3;
        bucket = s3.Bucket!;
        region = s3.Region;
        this.timeProvider = timeProvider;

        var credentials = new BasicAWSCredentials(s3.AccessKey, s3.SecretKey);
        client = new AmazonS3Client(credentials, CreateConfig(s3, s3.ServiceUrl));

        // Presigning happens locally, so a second client can sign for the origin browsers use.
        var publicUrl = string.IsNullOrWhiteSpace(s3.PublicServiceUrl) ? s3.ServiceUrl : s3.PublicServiceUrl;
        signingClient = new AmazonS3Client(credentials, CreateConfig(s3, publicUrl));
        publicProtocol = publicUrl is not null && publicUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            ? Protocol.HTTP
            : Protocol.HTTPS;
    }

    public async Task PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        await client.PutObjectAsync(
            new PutObjectRequest
            {
                BucketName = bucket,
                Key = key,
                InputStream = content,
                ContentType = contentType,
                AutoCloseStream = false
            },
            cancellationToken);
    }

    public async Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            var response = await client.GetObjectAsync(bucket, key, cancellationToken);
            return response.ResponseStream;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            throw new FileNotFoundException("The stored object does not exist.", key, exception);
        }
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        // S3 answers 204 for a missing key too.
        await client.DeleteObjectAsync(bucket, key, cancellationToken);
    }

    public SignedUrl GetReadUrl(string key, string downloadFileName, string contentType, TimeSpan lifetime)
    {
        var expiresAt = timeProvider.GetUtcNow().Add(lifetime);

        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = key,
            Verb = HttpVerb.GET,
            Protocol = publicProtocol,
            Expires = expiresAt.UtcDateTime
        };
        request.ResponseHeaderOverrides.ContentDisposition = ContentDispositions.Attachment(downloadFileName);
        request.ResponseHeaderOverrides.ContentType = contentType;

        return new SignedUrl(new Uri(signingClient.GetPreSignedURL(request)), expiresAt);
    }

    public SignedUrl GetStreamUrl(string key, string contentType, TimeSpan lifetime)
    {
        var expiresAt = timeProvider.GetUtcNow().Add(lifetime);

        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = key,
            Verb = HttpVerb.GET,
            Protocol = publicProtocol,
            Expires = expiresAt.UtcDateTime
        };
        request.ResponseHeaderOverrides.ContentType = contentType;

        return new SignedUrl(new Uri(signingClient.GetPreSignedURL(request)), expiresAt);
    }

    public async Task DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken)
    {
        StoragePrefixes.Require(prefix);

        var request = new ListObjectsV2Request { BucketName = bucket, Prefix = prefix };
        ListObjectsV2Response page;
        do
        {
            page = await client.ListObjectsV2Async(request, cancellationToken);
            var objects = page.S3Objects ?? [];
            if (objects.Count > 0)
            {
                // Up to 1,000 keys per page, the most one DeleteObjects call accepts.
                await client.DeleteObjectsAsync(
                    new DeleteObjectsRequest
                    {
                        BucketName = bucket,
                        Objects = objects.Select(item => new KeyVersion { Key = item.Key }).ToList(),
                        Quiet = true
                    },
                    cancellationToken);
            }

            request.ContinuationToken = page.NextContinuationToken;
        }
        while (page.IsTruncated == true);
    }

    /// <summary>Creates the bucket when missing (Development, <c>Storage:CreateBucketOnStartup</c>).</summary>
    public async Task EnsureBucketAsync(CancellationToken cancellationToken)
    {
        try
        {
            // With a ServiceURL the SDK otherwise takes the location from the machine's AWS profile,
            // and servers that check it (RustFS) refuse a bucket in another region.
            await client.PutBucketAsync(
                new PutBucketRequest { BucketName = bucket, BucketRegionName = region },
                cancellationToken);
        }
        catch (AmazonS3Exception exception)
            when (exception.ErrorCode is "BucketAlreadyOwnedByYou" or "BucketAlreadyExists")
        {
        }
    }

    /// <summary>Lets <paramref name="origins"/> read objects from the browser (spec 013 research R7).</summary>
    public Task ApplyCorsAsync(IReadOnlyList<string> origins, CancellationToken cancellationToken) =>
        client.PutCORSConfigurationAsync(
            new PutCORSConfigurationRequest
            {
                BucketName = bucket,
                Configuration = new CORSConfiguration
                {
                    Rules =
                    [
                        new CORSRule
                        {
                            AllowedOrigins = [.. origins],
                            AllowedMethods = ["GET", "HEAD"],
                            AllowedHeaders = ["Range"],
                            MaxAgeSeconds = StorageCors.MaxAgeSeconds
                        }
                    ]
                }
            },
            cancellationToken);

    /// <summary>A cheap call that fails when storage can't be reached (health check).</summary>
    public Task PingAsync(CancellationToken cancellationToken) =>
        client.ListObjectsV2Async(new ListObjectsV2Request { BucketName = bucket, MaxKeys = 1 }, cancellationToken);

    public void Dispose()
    {
        client.Dispose();
        signingClient.Dispose();
    }

    private static AmazonS3Config CreateConfig(S3StorageOptions s3, string? serviceUrl)
    {
        var config = new AmazonS3Config
        {
            ForcePathStyle = s3.ForcePathStyle,
            AuthenticationRegion = s3.Region,
            // S3-compatible servers don't all support the newer default checksums.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        };

        if (string.IsNullOrWhiteSpace(serviceUrl))
        {
            config.RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(s3.Region);
        }
        else
        {
            config.ServiceURL = serviceUrl;
        }

        return config;
    }
}
