namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlayback;

public enum GetRecordingPlaybackError
{
    /// <summary>Missing, Deleted, or the caller isn't a reader (research R10).</summary>
    NotFound,

    /// <summary>Recording, Processing or Failed (409).</summary>
    RecordingNotReady
}
