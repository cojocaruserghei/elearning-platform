namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

/// <summary>
/// One enrollment. <see cref="IsBlocked"/> is true while a teacher or admin removal blocks the student from
/// enrolling again (002 FR-006c); the catalog enroll button reads it (006 FR-011).
/// </summary>
public sealed record EnrollmentResponse(
    Guid Id,
    Guid CourseId,
    Guid StudentId,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    bool IsBlocked)
{
    public static EnrollmentResponse From(Domain.Entities.Enrollment enrollment) =>
        new(
            enrollment.Id,
            enrollment.CourseId,
            enrollment.StudentId,
            enrollment.Status.ToString(),
            enrollment.EnrolledAt,
            enrollment.WithdrawnAt,
            enrollment.IsBlocked);
}
