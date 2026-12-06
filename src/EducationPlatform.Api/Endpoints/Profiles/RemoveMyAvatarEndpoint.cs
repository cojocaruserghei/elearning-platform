using EducationPlatform.Application.Profiles.UseCases.Commands.RemoveMyAvatar;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Profiles;

/// <summary><c>DELETE /api/me/avatar</c> (014 US1 AC4, research R14). 204 also when there is no avatar.</summary>
public sealed class RemoveMyAvatarEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/me/avatar");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new RemoveMyAvatarCommand(), ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;

            case RemoveMyAvatarError.NotFound:
                await ProfileProblems.NotFoundAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected remove avatar error: {result.Error}");
        }
    }
}
