namespace EducationPlatform.Application.Enrollments.DTO;

/// <summary>
/// One student of the teacher's Students page (018 FR-012, FR-013): someone who is or was enrolled in at
/// least one of the teacher's courses. <see cref="Email"/> is only filled in for admins (014 FR-005).
/// </summary>
public sealed record TeacherStudent(
    Guid StudentId,
    string DisplayName,
    string? Email,
    string? AvatarKey,
    bool IsActive,
    DateTimeOffset FirstEnrolledAt,
    IReadOnlyList<TeacherStudentCourse> Courses);
