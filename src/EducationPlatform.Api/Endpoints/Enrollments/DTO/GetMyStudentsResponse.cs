namespace EducationPlatform.Api.Endpoints.Enrollments.DTO;

/// <summary>018 contracts/teacher-students-api.md.</summary>
public sealed record GetMyStudentsResponse(
    IReadOnlyList<TeacherStudentResponse> Items,
    IReadOnlyList<TeacherCourseOptionResponse> Courses,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

/// <summary>One student. <see cref="Email"/> is null for teachers (014 FR-005); <see cref="AvatarUrl"/> is signed, or null.</summary>
public sealed record TeacherStudentResponse(
    Guid StudentId,
    string DisplayName,
    string? Email,
    string? AvatarUrl,
    bool IsActive,
    DateTimeOffset FirstEnrolledAt,
    IReadOnlyList<TeacherStudentCourseResponse> Courses);

public sealed record TeacherStudentCourseResponse(
    Guid CourseId,
    string CourseTitle,
    string CourseStatus,
    string EnrollmentStatus,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? WithdrawnAt,
    bool WasRemoved);

public sealed record TeacherCourseOptionResponse(
    Guid CourseId,
    string Title,
    string Status);
