using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Users;

public sealed class GetCurrentUserEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/users/me");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetCurrentUserQuery(), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetCurrentUserError.Unauthenticated:
                    await Send.UnauthorizedAsync(ct);
                    return;

                case GetCurrentUserError.UserNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected get current user error: {result.Error}");
            }
        }

        await Send.OkAsync(CurrentUserResponse.From(result.User!, result.AvatarUrl), ct);
    }
}
