using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.GetUser;
using EducationPlatform.Application.Profiles.Services;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Users;

public sealed class GetUserEndpoint(ISender sender, AvatarUrls avatarUrls) : Endpoint<UserIdRequest>
{
    public override void Configure()
    {
        Get("/api/users/{id:guid}");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(UserIdRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new GetUserQuery(req.Id), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetUserError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case GetUserError.UserNotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected get user error: {result.Error}");
            }
        }

        await Send.OkAsync(UserResponse.From(result.User!, avatarUrls.For(result.User!.AvatarKey)), ct);
    }
}
