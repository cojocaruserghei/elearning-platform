namespace EducationPlatform.Api.Endpoints.CourseSessions.DTO;

/// <summary>The JSON body of <c>DELETE /api/courses/{courseId}/sessions/{sessionId}</c> (003 FR-014).</summary>
public sealed record CancelCourseSessionRequest(
    string Reason);
