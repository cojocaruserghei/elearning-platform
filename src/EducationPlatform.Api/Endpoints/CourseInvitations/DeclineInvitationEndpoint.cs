using EducationPlatform.Api.Endpoints.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.DeclineInvitation;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseInvitations;

/// <summary>Spec 008 User Story 3: the invited student declines for good.</summary>
public sealed class DeclineInvitationEndpoint(ISender sender)
    : Endpoint<DeclineInvitationRequest>
{
    public override void Configure()
    {
        Post("/api/me/invitations/{invitationId:guid}/decline");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(DeclineInvitationRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new DeclineInvitationCommand(req.InvitationId), ct);

        if (result.Succeeded)
        {
            await Send.NoContentAsync(ct);
            return;
        }

        switch (result.Error)
        {
            case DeclineInvitationError.Forbidden:
                await Send.ForbiddenAsync(ct);
                return;

            case DeclineInvitationError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            case DeclineInvitationError.NotPending:
                await InvitationConflicts.SendConflictAsync(HttpContext, InvitationConflicts.NotPending, ct);
                return;

            case DeclineInvitationError.NoLongerValid:
                await InvitationConflicts.SendConflictAsync(HttpContext, InvitationConflicts.NotValid, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected decline error: {result.Error}.");
        }
    }
}
