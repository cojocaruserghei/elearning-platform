namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;

/// <summary>What happened to one recipient of a send (FR-004).</summary>
public enum InvitationOutcome
{
    Invited,
    AlreadyEnrolled,
    AlreadyInvited,
    Declined,
    InvalidEmail,
    NotAStudent
}
