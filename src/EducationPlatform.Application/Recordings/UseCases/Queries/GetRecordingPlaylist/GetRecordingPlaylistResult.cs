namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlaylist;

public sealed record GetRecordingPlaylistResult(bool Succeeded, GetRecordingPlaylistError? Error, string? Playlist)
{
    public static GetRecordingPlaylistResult Success(string playlist) => new(true, null, playlist);

    public static GetRecordingPlaylistResult Failure(GetRecordingPlaylistError error) => new(false, error, null);
}
