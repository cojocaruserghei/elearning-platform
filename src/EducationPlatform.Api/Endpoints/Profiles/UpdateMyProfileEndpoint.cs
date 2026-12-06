using EducationPlatform.Api.Endpoints.Profiles.DTO;
using EducationPlatform.Application.Profiles.UseCases.Commands.UpdateMyProfile;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Profiles;

/// <summary><c>PUT /api/me/profile</c> (014 US1 AC2).</summary>
public sealed class UpdateMyProfileEndpoint(ISender sender) : Endpoint<UpdateMyProfileRequest>
{
    public override void Configure()
    {
        Put("/api/me/profile");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(UpdateMyProfileRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new UpdateMyProfileCommand(req.DisplayName, req.Bio, req.PreferredLanguage),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;

            case UpdateMyProfileError.NotFound:
                await ProfileProblems.NotFoundAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected update my profile error: {result.Error}");
        }
    }
}
