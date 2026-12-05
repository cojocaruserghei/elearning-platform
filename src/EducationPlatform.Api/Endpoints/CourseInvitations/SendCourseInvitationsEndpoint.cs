using EducationPlatform.Api.Endpoints.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseInvitations;

/// <summary>Spec 008 US1, US2: the course's teacher invites students and email addresses.</summary>
public sealed class SendCourseInvitationsEndpoint(ISender sender)
    : Endpoint<SendCourseInvitationsRequest, SendCourseInvitationsResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{id:guid}/invitations");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(SendCourseInvitationsRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new SendCourseInvitationsCommand(
                req.Id,
                req.StudentIds ?? [],
                req.Emails ?? []),
            ct);

        if (result.Succeeded)
        {
            await Send.OkAsync(SendCourseInvitationsResponse.From(result), ct);
            return;
        }

        switch (result.Error)
        {
            case SendCourseInvitationsError.Forbidden:
                await Send.ForbiddenAsync(ct);
                return;

            case SendCourseInvitationsError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            case SendCourseInvitationsError.CourseNotPublished:
                await InvitationConflicts.SendConflictAsync(HttpContext, InvitationConflicts.NotPublished, ct);
                return;

            case SendCourseInvitationsError.CourseStarted:
                await InvitationConflicts.SendConflictAsync(HttpContext, InvitationConflicts.Started, ct);
                return;

            case SendCourseInvitationsError.ConcurrentChange:
                await InvitationConflicts.SendConflictAsync(HttpContext, InvitationConflicts.ConcurrentChange, ct);
                return;

            case SendCourseInvitationsError.DailyLimitReached:
                await InvitationConflicts.SendDailyLimitAsync(HttpContext, result.RemainingToday, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected send invitations error: {result.Error}");
        }
    }
}
