using EducationPlatform.Application.Profiles.Models;

namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetMyProfile;

public sealed record GetMyProfileResult(
    bool Succeeded,
    UserProfile? Profile,
    string? AvatarUrl,
    GetMyProfileError? Error)
{
    public static GetMyProfileResult Success(UserProfile profile, string? avatarUrl) => new(true, profile, avatarUrl, null);

    public static GetMyProfileResult Failure(GetMyProfileError error) => new(false, null, null, error);
}
