using EducationPlatform.Application.Courses.Models;

namespace EducationPlatform.Api.Endpoints.Courses.DTO;

/// <summary>027 contracts/course-teacher-api.md section 3.</summary>
public sealed record GetCourseTeacherChangesResponse(IReadOnlyList<CourseTeacherChangeResponse> Items)
{
    public static GetCourseTeacherChangesResponse From(IReadOnlyList<CourseTeacherChangeItem> changes) =>
        new(changes
            .Select(change => new CourseTeacherChangeResponse(
                change.Id,
                change.ChangedAt,
                ToUser(change.ChangedBy),
                ToUser(change.PreviousTeacher),
                ToUser(change.NewTeacher)))
            .ToList());

    private static HistoryUserResponse ToUser(HistoryUser user) => new(user.Id, user.DisplayName);
}

public sealed record CourseTeacherChangeResponse(
    Guid Id,
    DateTimeOffset ChangedAt,
    HistoryUserResponse ChangedBy,
    HistoryUserResponse PreviousTeacher,
    HistoryUserResponse NewTeacher);

public sealed record HistoryUserResponse(
    Guid Id,
    string? DisplayName);
