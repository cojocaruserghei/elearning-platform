namespace EducationPlatform.Api.Endpoints.CourseInvitations.DTO;

/// <summary>The body of <c>POST /api/courses/{id}/invitations</c>. Both lists are optional.</summary>
public sealed class SendCourseInvitationsRequest
{
    /// <summary>The course, from the route.</summary>
    public Guid Id { get; set; }

    public List<Guid>? StudentIds { get; set; }

    public List<string>? Emails { get; set; }
}
