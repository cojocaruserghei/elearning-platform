namespace EducationPlatform.Application.Enrollments.DTO;

/// <summary>Filters for the teacher's Students page (018 FR-014, data-model.md).</summary>
public sealed record TeacherStudentFilter(
    string? Search,
    Guid? CourseId,
    TeacherStudentStatusFilter Status,
    int Page,
    int PageSize,
    bool SearchEmail);

public enum TeacherStudentStatusFilter
{
    All,

    /// <summary>At least one Active enrollment in the teacher's courses.</summary>
    Enrolled,

    /// <summary>No Active enrollment in the teacher's courses.</summary>
    Left
}
