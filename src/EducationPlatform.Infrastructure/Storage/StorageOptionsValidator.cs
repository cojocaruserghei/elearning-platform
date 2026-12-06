using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Storage;

public sealed class StorageOptionsValidator : IValidateOptions<StorageOptions>
{
    public ValidateOptionsResult Validate(string? name, StorageOptions options)
    {
        var errors = new List<string>();

        if (options.CourseQuotaBytes < 1)
        {
            errors.Add("Storage:CourseQuotaBytes must be positive.");
        }

        switch (options.Provider)
        {
            case StorageOptions.S3Provider:
                ValidateS3(options.S3, errors);
                break;

            case StorageOptions.AzureBlobProvider:
                if (string.IsNullOrWhiteSpace(options.AzureBlob.ConnectionString))
                {
                    errors.Add("Storage:AzureBlob:ConnectionString is required.");
                }

                if (string.IsNullOrWhiteSpace(options.AzureBlob.Container))
                {
                    errors.Add("Storage:AzureBlob:Container is required.");
                }

                break;

            default:
                errors.Add(
                    $"Storage:Provider must be '{StorageOptions.S3Provider}' or '{StorageOptions.AzureBlobProvider}'.");
                break;
        }

        foreach (var origin in options.CorsOrigins)
        {
            if (!IsOrigin(origin))
            {
                errors.Add("Storage:CorsOrigins must hold origins such as https://app.example.com (no path).");
                break;
            }
        }

        return errors.Count > 0 ? ValidateOptionsResult.Fail(errors) : ValidateOptionsResult.Success;
    }

    private static void ValidateS3(S3StorageOptions s3, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(s3.Bucket))
        {
            errors.Add("Storage:S3:Bucket is required.");
        }

        if (string.IsNullOrWhiteSpace(s3.AccessKey) || string.IsNullOrWhiteSpace(s3.SecretKey))
        {
            errors.Add("Storage:S3:AccessKey and Storage:S3:SecretKey are required.");
        }

        foreach (var (key, value) in new[] { ("ServiceUrl", s3.ServiceUrl), ("PublicServiceUrl", s3.PublicServiceUrl) })
        {
            if (!string.IsNullOrWhiteSpace(value) &&
                (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")))
            {
                errors.Add($"Storage:S3:{key} must be an absolute http or https URL.");
            }
        }

        if (string.IsNullOrWhiteSpace(s3.ServiceUrl) && string.IsNullOrWhiteSpace(s3.Region))
        {
            errors.Add("Storage:S3:Region is required when ServiceUrl is empty.");
        }
    }

    private static bool IsOrigin(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme is "http" or "https" &&
        uri.AbsolutePath == "/" &&
        string.IsNullOrEmpty(uri.Query) &&
        !value!.EndsWith('/');
}
