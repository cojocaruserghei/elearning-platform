using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Profiles;

namespace EducationPlatform.Application.Profiles.Services;

/// <summary>
/// Turns an avatar key into a signed URL valid for <see cref="ProfileOptions.AvatarLinkMinutes"/> (research R5).
/// Keys are immutable, so a URL never shows an old picture.
/// </summary>
public sealed class AvatarUrls(IFileStorage storage, ProfileOptions options)
{
    public string? For(string? avatarKey) =>
        string.IsNullOrEmpty(avatarKey)
            ? null
            : storage.GetStreamUrl(
                    avatarKey,
                    ProfileRules.AvatarContentType,
                    TimeSpan.FromMinutes(options.AvatarLinkMinutes))
                .Url.AbsoluteUri;
}
