namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlaylist;

public enum GetRecordingPlaylistError
{
    /// <summary>Bad signature, expired, or for another recording (401, empty body).</summary>
    InvalidToken,

    /// <summary>The recording isn't Ready any more, or its playlist is missing or unusable (404).</summary>
    NotFound
}
