using EducationPlatform.Infrastructure.Identity;
using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace EducationPlatform.Api.Endpoints.Users;

public class GetUserEndpoint(UserManager<ApplicationUser> userManager):
    Endpoint<GetUserRequest>
{
    public override async Task HandleAsync(GetUserRequest req, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(req.Id.ToString());
        if (user == null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }
        
        var groups = await userManager.GetRolesAsync(user);
        await Send.OkAsync(new
        {
            user.Id,
            user.Email,
            user.UserName,
            user.EmailConfirmed,
            user.IsActive,
            user.LockoutEnabled,
            user.LockoutEnd,
            Roles = groups
        }, ct);
    }

    public override void Configure()
    {
        Get("/api/users/{id:guid}");
        Policies("AdminOnly");
    }
}
