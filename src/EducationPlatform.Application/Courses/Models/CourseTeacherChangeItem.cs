namespace EducationPlatform.Application.Courses.Models;

/// <summary>A user in the teacher-change history; the name is null when the user can't be found or has none.</summary>
public sealed record HistoryUser(
    Guid Id,
    string? DisplayName);

/// <summary>One teacher change with the users' names (027 data-model.md "CourseTeacherChangeItem").</summary>
public sealed record CourseTeacherChangeItem(
    Guid Id,
    DateTimeOffset ChangedAt,
    HistoryUser ChangedBy,
    HistoryUser PreviousTeacher,
    HistoryUser NewTeacher);
