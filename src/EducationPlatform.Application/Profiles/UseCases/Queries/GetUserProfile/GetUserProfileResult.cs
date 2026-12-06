using EducationPlatform.Application.Profiles.Models;

namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;

/// <summary>Exactly one of <see cref="Full"/> and <see cref="Limited"/> is set on success.</summary>
public sealed record GetUserProfileResult(
    bool Succeeded,
    ProfileView? View,
    UserProfile? Full,
    LimitedUserProfile? Limited,
    string? AvatarUrl,
    GetUserProfileError? Error)
{
    public static GetUserProfileResult FullView(UserProfile profile, string? avatarUrl) =>
        new(true, ProfileView.Full, profile, null, avatarUrl, null);

    public static GetUserProfileResult LimitedView(LimitedUserProfile profile, string? avatarUrl) =>
        new(true, ProfileView.Limited, null, profile, avatarUrl, null);

    public static GetUserProfileResult Failure(GetUserProfileError error) =>
        new(false, null, null, null, null, error);
}
