using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.LiveKit;

public sealed class LiveKitOptionsValidator
    : IValidateOptions<LiveKitOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        LiveKitOptions options)
    {
        var errors = new List<string>();

        if (!Uri.TryCreate(options.Url, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https" or "ws" or "wss"))
        {
            errors.Add("LiveKit Url must be a valid absolute URL.");
        }

        if (!string.IsNullOrWhiteSpace(options.PublicUrl) &&
            (!Uri.TryCreate(options.PublicUrl, UriKind.Absolute, out var publicUri) ||
             publicUri.Scheme is not ("http" or "https" or "ws" or "wss")))
        {
            errors.Add("LiveKit PublicUrl must be a valid absolute URL when it is set.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            errors.Add("LiveKit ApiKey is required.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiSecret))
        {
            errors.Add("LiveKit ApiSecret is required.");
        }

        if (options.TokenLifetimeMinutes is < 1 or > 1440)
        {
            errors.Add(
                "LiveKit TokenLifetimeMinutes must be between 1 and 1440.");
        }

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }
}
