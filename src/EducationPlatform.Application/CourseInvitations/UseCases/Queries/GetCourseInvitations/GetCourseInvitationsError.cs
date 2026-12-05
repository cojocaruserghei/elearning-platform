namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;

public enum GetCourseInvitationsError
{
    /// <summary>Not the course's teacher, including Admins (FR-001).</summary>
    Forbidden,
    NotFound
}
