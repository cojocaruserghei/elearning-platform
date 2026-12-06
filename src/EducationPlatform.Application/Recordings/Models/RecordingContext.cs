using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Recordings.Models;

/// <summary>A recording with what readers and jobs need to know about its session.</summary>
public sealed record RecordingContext(
    SessionRecording Recording,
    Guid CourseId,
    Guid SessionId,
    string SessionTitle);
