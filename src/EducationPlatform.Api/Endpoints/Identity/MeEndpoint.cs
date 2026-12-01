using EducationPlatform.Application.Common.Interfaces;
using FastEndpoints;

namespace EducationPlatform.Api.Endpoints.Identity;

public class MeEndpoint(ICurrentUser currentUser) : EndpointWithoutRequest
{
    public override async Task HandleAsync(CancellationToken ct)
    {
        await Send.OkAsync(new
        {
            UserId = currentUser.UserId,
            IsAuthenticated = currentUser.IsAuthenticated,
            Roles = currentUser.Roles
        }, ct);
    }

    public override void Configure()
    {
        Get("/api/identity/me");
        Policies("AuthenticatedUser");
    }
}
