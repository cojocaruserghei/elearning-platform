using EducationPlatform.Application.Enrollments.DTO;

namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed record MyEnrollmentResponse(
    Guid Id,
    Guid CourseId,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    string CourseTitle,
    string? CourseDescription,
    string CourseStatus)
{
    public static MyEnrollmentResponse From(EnrollmentWithCourse item) =>
        new(
            item.Enrollment.Id,
            item.Enrollment.CourseId,
            item.Enrollment.Status.ToString(),
            item.Enrollment.EnrolledAt,
            item.Enrollment.WithdrawnAt,
            item.CourseTitle,
            item.CourseDescription,
            item.CourseStatus.ToString());
}
