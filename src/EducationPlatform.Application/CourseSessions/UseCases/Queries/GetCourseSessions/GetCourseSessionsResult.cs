using EducationPlatform.Application.CourseSessions.Models;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetCourseSessions;

public sealed record GetCourseSessionsResult(
    IReadOnlyList<CourseSession>? Sessions,
    GetCourseSessionsError? Error,
    IReadOnlyDictionary<Guid, SessionClassroomSummary>? Classrooms = null)
{
    public bool Succeeded => Sessions is not null;

    /// <summary>The classroom of a started session (017), or null before the session was started.</summary>
    public SessionClassroomSummary? ClassroomOf(Guid sessionId) =>
        Classrooms is not null && Classrooms.TryGetValue(sessionId, out var summary) ? summary : null;

    public static GetCourseSessionsResult Success(
        IReadOnlyList<CourseSession> sessions,
        IReadOnlyDictionary<Guid, SessionClassroomSummary>? classrooms = null) =>
        new(sessions, null, classrooms ?? new Dictionary<Guid, SessionClassroomSummary>());

    public static GetCourseSessionsResult Failure(
        GetCourseSessionsError error) =>
        new(null, error);
}
