using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.WatchLiveClassroom;

/// <summary>The observer pass and what the view-only screen shows about the session.</summary>
public sealed record ClassroomWatch(
    ClassroomConnectionToken Connection,
    Guid ClassroomId,
    Guid CourseId,
    Guid SessionId,
    string CourseTitle,
    string SessionTitle,
    DateTimeOffset StartedAt);

public sealed record WatchLiveClassroomResult(
    bool Succeeded,
    WatchLiveClassroomError? Error,
    ClassroomWatch? Watch)
{
    public static WatchLiveClassroomResult Success(
        ClassroomWatch watch)
        => new(true, null, watch);

    public static WatchLiveClassroomResult Failure(
        WatchLiveClassroomError error)
        => new(false, error, null);
}
