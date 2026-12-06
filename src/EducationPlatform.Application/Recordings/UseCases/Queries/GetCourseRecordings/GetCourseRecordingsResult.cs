using EducationPlatform.Application.Recordings.Models;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetCourseRecordings;

public sealed record GetCourseRecordingsResult(
    bool Succeeded,
    GetCourseRecordingsError? Error,
    IReadOnlyList<RecordingListItem> Recordings)
{
    public static GetCourseRecordingsResult Success(IReadOnlyList<RecordingListItem> recordings) => new(true, null, recordings);

    public static GetCourseRecordingsResult Failure(GetCourseRecordingsError error) => new(false, error, []);
}
