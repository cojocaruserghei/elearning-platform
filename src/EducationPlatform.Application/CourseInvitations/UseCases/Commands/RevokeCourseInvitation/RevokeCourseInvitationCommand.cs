using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.RevokeCourseInvitation;

/// <summary>Spec 008 User Story 4: the course's teacher withdraws a Pending invitation.</summary>
public sealed record RevokeCourseInvitationCommand(Guid CourseId, Guid InvitationId)
    : IRequest<RevokeCourseInvitationResult>;
