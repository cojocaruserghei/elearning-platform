using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

/// <summary>
/// Enrolls the current student. <see cref="InvitationToken"/> is the token from an invitation link
/// (spec 008 research R3); without one, a Pending invitation for the student is still used.
/// </summary>
public sealed record EnrollStudentCommand(Guid CourseId, string? InvitationToken = null)
    : IRequest<EnrollStudentResult>;
