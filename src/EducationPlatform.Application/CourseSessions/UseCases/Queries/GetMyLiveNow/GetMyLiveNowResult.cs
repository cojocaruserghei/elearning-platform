using EducationPlatform.Application.CourseSessions.Models;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyLiveNow;

/// <param name="Now">The server time both lists were chosen with.</param>
public sealed record GetMyLiveNowResult(
    bool Succeeded,
    GetMyLiveNowError? Error,
    DateTimeOffset Now,
    IReadOnlyList<LiveNowSession> Live,
    IReadOnlyList<LiveNowSession> Upcoming)
{
    public static GetMyLiveNowResult Success(
        DateTimeOffset now,
        IReadOnlyList<LiveNowSession> live,
        IReadOnlyList<LiveNowSession> upcoming)
        => new(true, null, now, live, upcoming);

    public static GetMyLiveNowResult Failure(
        GetMyLiveNowError error)
        => new(false, error, default, [], []);
}
