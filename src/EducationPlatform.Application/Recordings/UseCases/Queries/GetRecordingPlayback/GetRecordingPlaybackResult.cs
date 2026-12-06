namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlayback;

/// <summary>The endpoint builds the absolute playlist URL from <see cref="Token"/>, which is never logged.</summary>
public sealed record GetRecordingPlaybackResult(
    bool Succeeded,
    GetRecordingPlaybackError? Error,
    string? Token,
    DateTimeOffset ExpiresAt,
    DateTimeOffset StartedAt)
{
    public static GetRecordingPlaybackResult Success(string token, DateTimeOffset expiresAt, DateTimeOffset startedAt) =>
        new(true, null, token, expiresAt, startedAt);

    public static GetRecordingPlaybackResult Failure(GetRecordingPlaybackError error) => new(false, error, null, default, default);
}
