namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.RevokeCourseInvitation;

public enum RevokeCourseInvitationError
{
    /// <summary>Not the course's teacher, including Admins (FR-001).</summary>
    Forbidden,

    /// <summary>Unknown course, or the invitation isn't in this course.</summary>
    NotFound,

    NotPending
}
