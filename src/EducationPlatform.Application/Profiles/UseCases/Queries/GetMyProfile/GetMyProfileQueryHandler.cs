using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetMyProfile;

/// <summary>The caller's own full profile (US1 AC1).</summary>
public sealed class GetMyProfileQueryHandler(
    ICurrentUser currentUser,
    IUserProfileStore profiles,
    AvatarUrls avatarUrls)
    : IRequestHandler<GetMyProfileQuery, GetMyProfileResult>
{
    public async Task<GetMyProfileResult> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userId)
        {
            return GetMyProfileResult.Failure(GetMyProfileError.NotFound);
        }

        var profile = await profiles.GetAsync(userId, cancellationToken);

        return profile is null
            ? GetMyProfileResult.Failure(GetMyProfileError.NotFound)
            : GetMyProfileResult.Success(profile, avatarUrls.For(profile.AvatarKey));
    }
}
