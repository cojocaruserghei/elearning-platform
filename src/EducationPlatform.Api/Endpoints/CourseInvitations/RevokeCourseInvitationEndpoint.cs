using EducationPlatform.Api.Endpoints.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.RevokeCourseInvitation;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseInvitations;

/// <summary>Spec 008 User Story 4: the course's teacher revokes a Pending invitation.</summary>
public sealed class RevokeCourseInvitationEndpoint(ISender sender)
    : Endpoint<RevokeCourseInvitationRequest>
{
    public override void Configure()
    {
        Post("/api/courses/{id:guid}/invitations/{invitationId:guid}/revoke");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(RevokeCourseInvitationRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new RevokeCourseInvitationCommand(req.Id, req.InvitationId), ct);

        if (result.Succeeded)
        {
            await Send.NoContentAsync(ct);
            return;
        }

        switch (result.Error)
        {
            case RevokeCourseInvitationError.Forbidden:
                await Send.ForbiddenAsync(ct);
                return;

            case RevokeCourseInvitationError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            case RevokeCourseInvitationError.NotPending:
                await InvitationConflicts.SendConflictAsync(HttpContext, InvitationConflicts.NotPending, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected revoke error: {result.Error}.");
        }
    }
}
