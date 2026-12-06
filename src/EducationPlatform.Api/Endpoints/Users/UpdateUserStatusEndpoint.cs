using EducationPlatform.Api.Endpoints.Identity;
using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserStatus;
using EducationPlatform.Application.Profiles.Services;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Users;

public sealed class UpdateUserStatusEndpoint(ISender sender, AvatarUrls avatarUrls) : Endpoint<UpdateUserStatusRequest>
{
    public override void Configure()
    {
        Put("/api/users/{id:guid}/status");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(UpdateUserStatusRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new UpdateUserStatusCommand(req.Id, req.IsActive), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case UpdateUserStatusError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case UpdateUserStatusError.CannotDeactivateSelf:
                    await IdentityProblems.SendCannotChangeSelfAsync(
                        HttpContext,
                        "You can't deactivate your own account.",
                        ct);
                    return;

                case UpdateUserStatusError.UserNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                case UpdateUserStatusError.LastActiveAdmin:
                    await IdentityProblems.SendLastActiveAdminAsync(HttpContext, ct);
                    return;

                case UpdateUserStatusError.ConcurrentChange:
                    await IdentityProblems.SendConcurrentChangeAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected update user status error: {result.Error}");
            }
        }

        await Send.OkAsync(UserResponse.From(result.User!, avatarUrls.For(result.User!.AvatarKey)), ct);
    }
}
