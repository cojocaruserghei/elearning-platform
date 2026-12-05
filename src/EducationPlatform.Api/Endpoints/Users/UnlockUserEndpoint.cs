using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Commands.UnlockUser;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Users;

/// <summary>005 Gap 10: ends a lockout and resets the failed-login count.</summary>
public sealed class UnlockUserEndpoint(ISender sender) : Endpoint<UserIdRequest>
{
    public override void Configure()
    {
        Post("/api/users/{id:guid}/unlock");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(UserIdRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new UnlockUserCommand(req.Id), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case UnlockUserError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case UnlockUserError.UserNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected unlock user error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
