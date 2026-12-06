using EducationPlatform.Application.Enrollments.DTO;

namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

/// <summary>
/// One enrollment with its course. <see cref="IsBlocked"/> (014) is true after a staff removal until the
/// block is lifted; such an enrollment is <c>Withdrawn</c>.
/// </summary>
public sealed record MyEnrollmentResponse(
    Guid Id,
    Guid CourseId,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    string CourseTitle,
    string? CourseDescription,
    string CourseStatus,
    bool IsBlocked)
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
            item.CourseStatus.ToString(),
            item.Enrollment.IsBlocked);
}
