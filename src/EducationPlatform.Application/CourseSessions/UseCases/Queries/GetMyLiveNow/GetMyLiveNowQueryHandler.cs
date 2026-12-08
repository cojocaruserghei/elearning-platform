using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyLiveNow;

/// <summary>
/// Sessions of the courses the caller teaches (Teacher role) and is actively enrolled in (Student role), each
/// once (018 research R2). The Admin role adds nothing: Admins use the 016 Live classes page.
/// </summary>
public sealed class GetMyLiveNowQueryHandler(
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    ICourseSessionRepository courseSessionRepository)
    : IRequestHandler<GetMyLiveNowQuery, GetMyLiveNowResult>
{
    /// <summary>How far ahead the upcoming list reaches (018 FR-005).</summary>
    public static readonly TimeSpan UpcomingRange = TimeSpan.FromDays(7);

    public async Task<GetMyLiveNowResult> Handle(
        GetMyLiveNowQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return GetMyLiveNowResult.Failure(GetMyLiveNowError.Forbidden);
        }

        var includeTaught = currentUser.IsInRole("Teacher");
        var includeEnrolled = currentUser.IsInRole("Student");

        if (!includeTaught && !includeEnrolled)
        {
            return GetMyLiveNowResult.Failure(GetMyLiveNowError.Forbidden);
        }

        var now = timeProvider.GetUtcNow();
        var (live, upcoming) = await courseSessionRepository.GetLiveNowForUserAsync(
            currentUser.UserId.Value,
            includeTaught,
            includeEnrolled,
            now,
            now + UpcomingRange,
            cancellationToken);

        return GetMyLiveNowResult.Success(now, live, upcoming);
    }
}
