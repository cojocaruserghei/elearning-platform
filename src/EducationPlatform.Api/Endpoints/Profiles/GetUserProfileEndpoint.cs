using EducationPlatform.Api.Endpoints.Profiles.DTO;
using EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Profiles;

/// <summary>
/// <c>GET /api/users/{id}/profile</c> (014 US2, US3): full for the user and Admins, limited for a linked
/// teacher, 404 for anyone else (research R6).
/// </summary>
public sealed class GetUserProfileEndpoint(ISender sender) : Endpoint<UserProfileRequest>
{
    public override void Configure()
    {
        Get("/api/users/{Id:guid}/profile");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(UserProfileRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new GetUserProfileQuery(req.Id), ct);

        switch (result)
        {
            case { View: ProfileView.Full, Full: { } full }:
                await Send.OkAsync(UserProfileResponse.From(full, result.AvatarUrl), ct);
                return;

            case { View: ProfileView.Limited, Limited: { } limited }:
                await Send.OkAsync(LimitedUserProfileResponse.From(limited, result.AvatarUrl), ct);
                return;

            case { Error: GetUserProfileError.NotFound }:
                await ProfileProblems.NotFoundAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected get user profile error: {result.Error}");
        }
    }
}
