namespace EducationPlatform.Application.Recordings.UseCases.Commands.DeleteRecording;

public enum DeleteRecordingError
{
    /// <summary>Missing or already Deleted (404).</summary>
    NotFound,

    /// <summary>Still Recording or Processing (409).</summary>
    RecordingInProgress,

    /// <summary>The recording changed while it was being deleted (409).</summary>
    ConcurrentChange
}
