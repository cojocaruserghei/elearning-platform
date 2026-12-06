namespace EducationPlatform.Application.Recordings.UseCases.Commands.DeleteRecording;

public sealed record DeleteRecordingResult(bool Succeeded, DeleteRecordingError? Error)
{
    public static DeleteRecordingResult Success() => new(true, null);

    public static DeleteRecordingResult Failure(DeleteRecordingError error) => new(false, error);
}
