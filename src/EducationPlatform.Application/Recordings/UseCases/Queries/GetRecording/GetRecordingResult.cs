using EducationPlatform.Application.Recordings.Models;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecording;

public sealed record GetRecordingResult(
    bool Succeeded,
    GetRecordingError? Error,
    RecordingListItem? Recording,
    Guid CourseId,
    string? CourseTitle)
{
    public static GetRecordingResult Success(RecordingListItem recording, Guid courseId, string courseTitle) =>
        new(true, null, recording, courseId, courseTitle);

    public static GetRecordingResult Failure(GetRecordingError error) => new(false, error, null, Guid.Empty, null);
}
