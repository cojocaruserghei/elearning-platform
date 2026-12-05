using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;

/// <summary>
/// Invites registered students by ID and people by email to a course (spec 008 US1, US2). Both lists are
/// optional; together they hold 1–50 entries (FR-013).
/// </summary>
public sealed record SendCourseInvitationsCommand(
    Guid CourseId,
    IReadOnlyList<Guid> StudentIds,
    IReadOnlyList<string> Emails) : IRequest<SendCourseInvitationsResult>;
