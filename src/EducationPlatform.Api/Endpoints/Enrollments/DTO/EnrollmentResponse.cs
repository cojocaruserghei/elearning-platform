namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed record EnrollmentResponse(
    Guid Id,
    Guid CourseId,
    Guid StudentId,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt)
{
    public static EnrollmentResponse From(Domain.Entities.Enrollment enrollment) =>
        new(
            enrollment.Id,
            enrollment.CourseId,
            enrollment.StudentId,
            enrollment.Status.ToString(),
            enrollment.EnrolledAt,
            enrollment.WithdrawnAt);
}
