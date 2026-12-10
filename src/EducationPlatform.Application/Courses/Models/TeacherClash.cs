using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Models;

/// <summary>One session in a clash (027 data-model.md "TeacherClash").</summary>
public sealed record ClashSession(
    Guid SessionId,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

/// <summary>
/// An upcoming Scheduled session of the course (<paramref name="Session"/>) whose time overlaps a Scheduled or Live
/// session of another course the selected teacher teaches (027 data-model.md "Clash rule").
/// </summary>
public sealed record TeacherClash(
    ClashSession Session,
    ClashSession ClashingSession,
    CourseSessionStatus ClashingStatus,
    Guid ClashingCourseId,
    string ClashingCourseTitle);
