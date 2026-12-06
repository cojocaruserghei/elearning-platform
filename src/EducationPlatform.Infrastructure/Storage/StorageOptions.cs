using EducationPlatform.Application.Courses.Materials;

namespace EducationPlatform.Infrastructure.Storage;

/// <summary>The <c>Storage</c> section (spec 012 research R2, docs/storage-and-scanning.md).</summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";
    public const string S3Provider = "S3";
    public const string AzureBlobProvider = "AzureBlob";

    public string? Provider { get; set; }

    public long CourseQuotaBytes { get; set; } = MaterialOptions.DefaultQuotaBytes;

    /// <summary>Creates the bucket or container at startup. Meant for Development.</summary>
    public bool CreateBucketOnStartup { get; set; }

    /// <summary>
    /// Frontend origins allowed to <c>GET</c> from the bucket, for HLS segments played in the browser (spec
    /// 013 research R7). Applied with <see cref="CreateBucketOnStartup"/> only; elsewhere the operator sets
    /// the bucket's CORS rules (docs/session-recordings.md).
    /// </summary>
    public List<string> CorsOrigins { get; set; } = [];

    public S3StorageOptions S3 { get; set; } = new();

    public AzureBlobStorageOptions AzureBlob { get; set; } = new();
}

public sealed class S3StorageOptions
{
    /// <summary>The endpoint the API calls. Empty for AWS S3, which then uses <see cref="Region"/>.</summary>
    public string? ServiceUrl { get; set; }

    /// <summary>The origin browsers use in signed URLs, when it differs from <see cref="ServiceUrl"/>.</summary>
    public string? PublicServiceUrl { get; set; }

    public string Region { get; set; } = "us-east-1";

    public string? Bucket { get; set; }

    public string? AccessKey { get; set; }

    public string? SecretKey { get; set; }

    /// <summary>True for RustFS and other self-hosted S3 servers.</summary>
    public bool ForcePathStyle { get; set; }
}

public sealed class AzureBlobStorageOptions
{
    public string? ConnectionString { get; set; }

    public string? Container { get; set; }
}
