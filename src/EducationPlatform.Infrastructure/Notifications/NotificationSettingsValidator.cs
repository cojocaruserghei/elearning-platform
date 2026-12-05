using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>
/// Validates <see cref="NotificationSettings"/> on start (contracts/configuration.md). Outside
/// Development the published development key is refused.
/// </summary>
public sealed class NotificationSettingsValidator(IHostEnvironment environment)
    : IValidateOptions<NotificationSettings>
{
    public ValidateOptionsResult Validate(string? name, NotificationSettings options)
    {
        var errors = new List<string>();

        if (!Uri.TryCreate(options.ApiPublicBaseUrl, UriKind.Absolute, out var baseUrl) ||
            baseUrl.Scheme is not ("http" or "https"))
        {
            errors.Add("Notifications:ApiPublicBaseUrl is required and must be an absolute http or https URL.");
        }

        var keys = options.Unsubscribe?.Keys ?? [];
        if (keys.Count == 0)
        {
            errors.Add("Notifications:Unsubscribe:Keys needs at least one key.");
        }

        foreach (var key in keys)
        {
            if (key.Id is < 1 or > 255)
            {
                errors.Add("Notifications:Unsubscribe:Keys: each Id must be between 1 and 255.");
            }

            if (!TryDecodeSecret(key.Secret, out var bytes) || bytes.Length < UnsubscribeKey.MinSecretBytes)
            {
                errors.Add(
                    $"Notifications:Unsubscribe:Keys: the secret of key {key.Id} must be base64 of at least {UnsubscribeKey.MinSecretBytes} bytes.");
            }
            else if (key.Secret == NotificationSettings.DevelopmentSecret && !environment.IsDevelopment())
            {
                errors.Add(
                    $"Notifications:Unsubscribe:Keys: key {key.Id} uses the published development secret, which is refused outside Development.");
            }
        }

        if (keys.GroupBy(key => key.Id).Any(group => group.Count() > 1))
        {
            errors.Add("Notifications:Unsubscribe:Keys: each Id must be unique.");
        }

        if (options.Retention < TimeSpan.FromDays(1))
        {
            errors.Add("Notifications:Retention must be at least one day.");
        }

        if (options.Digest is null || options.Digest.BatchSize is < 1 or > DigestSettings.MaxBatchSize)
        {
            errors.Add($"Notifications:Digest:BatchSize must be between 1 and {DigestSettings.MaxBatchSize}.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    internal static bool TryDecodeSecret(string? secret, out byte[] bytes)
    {
        bytes = [];

        if (string.IsNullOrWhiteSpace(secret))
        {
            return false;
        }

        var buffer = new byte[secret.Length];
        if (!Convert.TryFromBase64String(secret, buffer, out var written))
        {
            return false;
        }

        bytes = buffer[..written];
        return true;
    }
}
