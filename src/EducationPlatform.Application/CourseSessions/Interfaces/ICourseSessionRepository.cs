using EducationPlatform.Application.Courses.Models;
using EducationPlatform.Application.CourseSessions.DTO;
using EducationPlatform.Application.CourseSessions.Models;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.CourseSessions.Interfaces;

public interface ICourseSessionRepository
{
    Task AddAsync(
        CourseSession session,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseSession>> GetByCourseAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the course's sessions tracked for changes, unlike <see cref="GetByCourseAsync"/>.
    /// </summary>
    Task<IReadOnlyList<CourseSession>> GetByCourseForUpdateAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The classroom of each started session of the course, with whether its chat has a message (017).
    /// Sessions that were never started have none.
    /// </summary>
    Task<IReadOnlyList<SessionClassroomSummary>> GetClassroomSummariesAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    Task<CourseSession?> GetByIdAsync(
        Guid sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether any Scheduled or Live session of a course taught by <paramref name="teacherId"/> overlaps
    /// [<paramref name="startsAt"/>, <paramref name="endsAt"/>). Back-to-back sessions don't overlap
    /// (003 FR-003b).
    /// </summary>
    Task<bool> HasOverlappingSessionAsync(
        Guid teacherId,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        Guid? excludedSessionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Each Scheduled session of <paramref name="courseId"/> ending after <paramref name="now"/>, paired with each
    /// Scheduled or Live session of another course taught by <paramref name="teacherId"/> whose range overlaps it,
    /// as in <see cref="HasOverlappingSessionAsync"/>. Ordered by the course's session start, then the other's
    /// (027 research R8).
    /// </summary>
    Task<IReadOnlyList<TeacherClash>> GetTeacherClashesAsync(
        Guid courseId,
        Guid teacherId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether any session of the course is Live or Completed. A Cancelled session never started
    /// (008 research R4).
    /// </summary>
    Task<bool> HasStartedSessionAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// One page of the sessions that are Live with an Open classroom, ordered by when they went live (the
    /// classroom's <c>CreatedAt</c>), then by session id (016 research R1, R2).
    /// </summary>
    Task<(IReadOnlyList<LiveCourseSession> Items, int TotalCount)> GetLivePageAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CourseSessionWithCourse>> GetAllWithCoursesAsync(
        CourseSessionRange range,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sessions of the courses <paramref name="userId"/> teaches (when <paramref name="includeTaught"/>) or is
    /// actively enrolled in (when <paramref name="includeEnrolled"/>), each session once, ordered by
    /// <c>StartsAt</c> then <c>Id</c> (010 research R2).
    /// </summary>
    Task<IReadOnlyList<CourseSessionWithCourse>> GetForUserWithCoursesAsync(
        Guid userId,
        bool includeTaught,
        bool includeEnrolled,
        CourseSessionRange range,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The user's live sessions (Live, with an Open classroom; by when it opened) and upcoming sessions
    /// (Scheduled, ending after <paramref name="now"/> and starting before <paramref name="until"/>; by start),
    /// on courses the user teaches or is actively enrolled in, each once (018 research R1–R2).
    /// </summary>
    Task<(IReadOnlyList<LiveNowSession> Live, IReadOnlyList<LiveNowSession> Upcoming)> GetLiveNowForUserAsync(
        Guid userId,
        bool includeTaught,
        bool includeEnrolled,
        DateTimeOffset now,
        DateTimeOffset until,
        CancellationToken cancellationToken = default);
}
