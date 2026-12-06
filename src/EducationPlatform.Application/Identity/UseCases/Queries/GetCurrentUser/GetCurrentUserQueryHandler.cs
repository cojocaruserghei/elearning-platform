using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler(
    ICurrentUser currentUser,
    IIdentityService identityService,
    AvatarUrls avatarUrls)
    : IRequestHandler<GetCurrentUserQuery, GetCurrentUserResult>
{
    public async Task<GetCurrentUserResult> Handle(
        GetCurrentUserQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is not { } userId)
        {
            return GetCurrentUserResult.Failure(GetCurrentUserError.Unauthenticated);
        }

        var user = await identityService.FindByIdAsync(userId, cancellationToken);

        return user is null
            ? GetCurrentUserResult.Failure(GetCurrentUserError.UserNotFound)
            : GetCurrentUserResult.Success(user, avatarUrls.For(user.AvatarKey));
    }
}
