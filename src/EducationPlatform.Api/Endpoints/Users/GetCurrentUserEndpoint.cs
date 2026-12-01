using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Infrastructure.Identity;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;

namespace EducationPlatform.Api.Endpoints.Users;

public sealed class GetCurrentUserEndpoint(
    ICurrentUser currentUser,
    UserManager<ApplicationUser> userManager)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/users/me");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (currentUser.UserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var user = await userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var roles = await userManager.GetRolesAsync(user);

        await Send.OkAsync(new
        {
            user.Id,
            user.Email,
            user.UserName,
            user.DisplayName,
            user.EmailConfirmed,
            Roles = roles
        }, ct);
    }
}
