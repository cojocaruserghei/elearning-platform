using EducationPlatform.Application.Profiles.Services;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Profiles;

/// <summary>Validates <see cref="ProfileOptions"/> on start: every value must be positive (data-model.md "Settings").</summary>
public sealed class ProfileOptionsValidator : IValidateOptions<ProfileOptions>
{
    public ValidateOptionsResult Validate(string? name, ProfileOptions options)
    {
        var errors = new List<string>();

        if (options.AvatarMaxBytes <= 0)
        {
            errors.Add("Profiles:AvatarMaxBytes must be positive.");
        }

        if (options.AvatarMaxPixels <= 0)
        {
            errors.Add("Profiles:AvatarMaxPixels must be positive.");
        }

        if (options.AvatarSize <= 0)
        {
            errors.Add("Profiles:AvatarSize must be positive.");
        }

        if (options.AvatarLinkMinutes <= 0)
        {
            errors.Add("Profiles:AvatarLinkMinutes must be positive.");
        }

        if (options.PendingRescanAfterMinutes <= 0)
        {
            errors.Add("Profiles:PendingRescanAfterMinutes must be positive.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
