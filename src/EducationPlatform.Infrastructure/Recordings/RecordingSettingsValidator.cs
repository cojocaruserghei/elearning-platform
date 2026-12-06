using EducationPlatform.Application.Recordings.Services;
using EducationPlatform.Infrastructure.Notifications;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Recordings;

/// <summary>
/// Validates <see cref="RecordingSettings"/> on start (data-model.md "Settings"). Outside Development the
/// published development key is refused.
/// </summary>
public sealed class RecordingSettingsValidator(IHostEnvironment environment) : IValidateOptions<RecordingSettings>
{
    public ValidateOptionsResult Validate(string? name, RecordingSettings options)
    {
        var errors = new List<string>();

        if (!IsHttpUrl(options.LayoutUrl))
        {
            errors.Add("Recordings:LayoutUrl is required and must be an absolute http or https URL.");
        }

        if (!string.IsNullOrWhiteSpace(options.EgressStorageEndpoint) && !IsHttpUrl(options.EgressStorageEndpoint))
        {
            errors.Add("Recordings:EgressStorageEndpoint must be an absolute http or https URL.");
        }

        if (options.PlaybackLinkMinutes is < 1 or > RecordingOptions.MaxPlaybackLinkMinutes)
        {
            errors.Add("Recordings:PlaybackLinkMinutes must be between 1 and 10.");
        }

        var keys = options.Playback?.Keys ?? [];
        if (keys.Count == 0)
        {
            errors.Add("Recordings:Playback:Keys needs at least one key.");
        }

        foreach (var key in keys)
        {
            if (key.Id is < 1 or > 255)
            {
                errors.Add("Recordings:Playback:Keys: each Id must be between 1 and 255.");
            }

            if (!NotificationSettingsValidator.TryDecodeSecret(key.Secret, out var bytes) ||
                bytes.Length < PlaybackKey.MinSecretBytes)
            {
                errors.Add(
                    $"Recordings:Playback:Keys: the secret of key {key.Id} must be base64 of at least {PlaybackKey.MinSecretBytes} bytes.");
            }
            else if (key.Secret == RecordingSettings.DevelopmentSecret && !environment.IsDevelopment())
            {
                errors.Add(
                    $"Recordings:Playback:Keys: key {key.Id} uses the published development secret, which is refused outside Development.");
            }
        }

        if (keys.GroupBy(key => key.Id).Any(group => group.Count() > 1))
        {
            errors.Add("Recordings:Playback:Keys: each Id must be unique.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private static bool IsHttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";
}
