using EducationPlatform.Application.Courses.Models;

namespace EducationPlatform.Api.Endpoints.Courses.DTO;

/// <summary>027 contracts/course-teacher-api.md section 2.</summary>
public sealed record GetCourseTeacherClashesResponse(IReadOnlyList<TeacherClashResponse> Items)
{
    public static GetCourseTeacherClashesResponse From(IReadOnlyList<TeacherClash> clashes) =>
        new(clashes
            .Select(clash => new TeacherClashResponse(
                new ClashSessionResponse(
                    clash.Session.SessionId,
                    clash.Session.Title,
                    clash.Session.StartsAt,
                    clash.Session.EndsAt),
                new ClashingSessionResponse(
                    clash.ClashingSession.SessionId,
                    clash.ClashingSession.Title,
                    clash.ClashingSession.StartsAt,
                    clash.ClashingSession.EndsAt,
                    clash.ClashingStatus.ToString(),
                    clash.ClashingCourseId,
                    clash.ClashingCourseTitle)))
            .ToList());
}

public sealed record TeacherClashResponse(
    ClashSessionResponse Session,
    ClashingSessionResponse ClashingSession);

public sealed record ClashSessionResponse(
    Guid Id,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public sealed record ClashingSessionResponse(
    Guid Id,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    Guid CourseId,
    string CourseTitle);
