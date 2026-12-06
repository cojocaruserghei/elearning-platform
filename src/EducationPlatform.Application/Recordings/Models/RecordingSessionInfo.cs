using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Recordings.Models;

/// <summary>A session's course, current status and classroom, read fresh from the database.</summary>
public sealed record RecordingSessionInfo(
    Guid SessionId,
    Guid CourseId,
    CourseSessionStatus Status,
    Guid? ClassroomId);
