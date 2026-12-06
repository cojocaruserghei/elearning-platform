using EducationPlatform.Api.Endpoints.Identity;
using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;
using EducationPlatform.Application.Profiles.Services;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Users;

/// <summary>
/// <c>PUT</c>, like status: the body replaces the user's whole role list (005 Gap 9).
/// </summary>
public sealed class UpdateUserRolesEndpoint(ISender sender, AvatarUrls avatarUrls) : Endpoint<UpdateUserRolesRequest>
{
    public override void Configure()
    {
        Put("/api/users/{id:guid}/roles");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(UpdateUserRolesRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new UpdateUserRolesCommand(req.Id, req.Roles), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case UpdateUserRolesError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case UpdateUserRolesError.CannotChangeOwnRoles:
                    await IdentityProblems.SendCannotChangeSelfAsync(
                        HttpContext,
                        "You can't change your own roles.",
                        ct);
                    return;

                case UpdateUserRolesError.UserNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case UpdateUserRolesError.UnknownRole:
                    await IdentityProblems.SendUnknownRoleAsync(HttpContext, ct);
                    return;

                case UpdateUserRolesError.LastActiveAdmin:
                    await IdentityProblems.SendLastActiveAdminAsync(HttpContext, ct);
                    return;

                case UpdateUserRolesError.ConcurrentChange:
                    await IdentityProblems.SendConcurrentChangeAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected update user roles error: {result.Error}");
            }
        }

        await Send.OkAsync(UserResponse.From(result.User!, avatarUrls.For(result.User!.AvatarKey)), ct);
    }
}
