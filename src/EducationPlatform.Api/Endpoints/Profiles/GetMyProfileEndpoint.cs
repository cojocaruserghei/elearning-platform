using EducationPlatform.Api.Endpoints.Profiles.DTO;
using EducationPlatform.Application.Profiles.UseCases.Queries.GetMyProfile;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Profiles;

/// <summary><c>GET /api/me/profile</c> (014 US1 AC1).</summary>
public sealed class GetMyProfileEndpoint(ISender sender) : EndpointWithoutRequest<MyProfileResponse>
{
    public override void Configure()
    {
        Get("/api/me/profile");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyProfileQuery(), ct);

        switch (result.Error)
        {
            case null:
                await Send.OkAsync(MyProfileResponse.From(result.Profile!, result.AvatarUrl), ct);
                return;

            case GetMyProfileError.NotFound:
                await ProfileProblems.NotFoundAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected get my profile error: {result.Error}");
        }
    }
}
