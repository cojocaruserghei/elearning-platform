using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Profiles.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using MediatR;

namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;

/// <summary>
/// Research R6: the user themself and Admins (also Admin + Teacher) get the full profile; a teacher linked
/// to the user through any enrollment in one of their courses gets the limited one, read with
/// <see cref="IUserProfileStore.GetLimitedAsync"/> so no other column is loaded; anyone else gets
/// <see cref="GetUserProfileError.NotFound"/>, the same as for a missing user.
/// </summary>
public sealed class GetUserProfileQueryHandler(
    ICurrentUser currentUser,
    IUserProfileStore profiles,
    IEnrollmentRepository enrollments,
    AvatarUrls avatarUrls)
    : IRequestHandler<GetUserProfileQuery, GetUserProfileResult>
{
    public async Task<GetUserProfileResult> Handle(GetUserProfileQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } callerId)
        {
            return GetUserProfileResult.Failure(GetUserProfileError.NotFound);
        }

        if (callerId == request.UserId || currentUser.IsInRole(IdentityRules.AdminRole))
        {
            var full = await profiles.GetAsync(request.UserId, cancellationToken);
            return full is null
                ? GetUserProfileResult.Failure(GetUserProfileError.NotFound)
                : GetUserProfileResult.FullView(full, avatarUrls.For(full.AvatarKey));
        }

        if (currentUser.IsInRole(IdentityRules.TeacherRole) &&
            await enrollments.IsStudentLinkedToTeacherAsync(request.UserId, callerId, cancellationToken))
        {
            var limited = await profiles.GetLimitedAsync(request.UserId, cancellationToken);
            return limited is null
                ? GetUserProfileResult.Failure(GetUserProfileError.NotFound)
                : GetUserProfileResult.LimitedView(limited, avatarUrls.For(limited.AvatarKey));
        }

        return GetUserProfileResult.Failure(GetUserProfileError.NotFound);
    }
}
