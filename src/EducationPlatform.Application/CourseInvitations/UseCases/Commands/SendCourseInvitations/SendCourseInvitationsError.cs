namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;

public enum SendCourseInvitationsError
{
    /// <summary>Not the course's teacher, including Admins (FR-001).</summary>
    Forbidden,
    NotFound,
    CourseNotPublished,
    CourseStarted,

    /// <summary>FR-013: the request would pass 200 new invitations today. Nothing was saved.</summary>
    DailyLimitReached,

    /// <summary>Research R8: another send created a Pending invitation for the same target first.</summary>
    ConcurrentChange
}
