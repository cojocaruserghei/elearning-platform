using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetUser;

public sealed class GetUserQueryHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<GetUserQuery, GetUserResult>
{
    public async Task<GetUserResult> Handle(
        GetUserQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return GetUserResult.Failure(GetUserError.Forbidden);
        }

        var user = await identityService.FindByIdAsync(request.UserId, cancellationToken);

        return user is null
            ? GetUserResult.Failure(GetUserError.UserNotFound)
            : GetUserResult.Success(user);
    }
}
