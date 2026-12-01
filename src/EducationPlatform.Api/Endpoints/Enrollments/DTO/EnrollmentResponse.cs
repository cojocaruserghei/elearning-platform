namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

public sealed record EnrollmentResponse(
    Guid Id,
    Guid CourseId,
    Guid StudentId,
    string Status,
    DateTimeOffset EnrolledAt);
