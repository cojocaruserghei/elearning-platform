using EducationPlatform.Api.Endpoints.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetMyInvitations;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseInvitations;

/// <summary>Spec 008 User Story 3: the student's usable invitations.</summary>
public sealed class GetMyInvitationsEndpoint(ISender sender)
    : EndpointWithoutRequest<MyInvitationsResponse>
{
    public override void Configure()
    {
        Get("/api/me/invitations");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyInvitationsQuery(), ct);

        await Send.OkAsync(MyInvitationsResponse.From(result), ct);
    }
}
