namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed record MyEnrollmentResponse(
    Guid Id,
    Guid CourseId,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    string CourseTitle,
    string? CourseDescription);
