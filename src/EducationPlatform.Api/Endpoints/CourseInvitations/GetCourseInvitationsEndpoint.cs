using EducationPlatform.Api.Endpoints.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseInvitations;

/// <summary>Spec 008 User Story 4: the course's teacher lists its invitations.</summary>
public sealed class GetCourseInvitationsEndpoint(ISender sender)
    : Endpoint<GetCourseInvitationsRequest, CourseInvitationListResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{id:guid}/invitations");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(GetCourseInvitationsRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetCourseInvitationsQuery(req.Id, req.Status, req.Page, req.PageSize),
            ct);

        if (result.Succeeded)
        {
            await Send.OkAsync(CourseInvitationListResponse.From(result), ct);
            return;
        }

        switch (result.Error)
        {
            case GetCourseInvitationsError.Forbidden:
                await Send.ForbiddenAsync(ct);
                return;

            case GetCourseInvitationsError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected invitation list error: {result.Error}.");
        }
    }
}
