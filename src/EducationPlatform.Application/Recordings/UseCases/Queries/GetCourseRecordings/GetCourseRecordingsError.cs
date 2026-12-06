namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetCourseRecordings;

public enum GetCourseRecordingsError
{
    /// <summary>The course is missing or the caller isn't one of its readers (research R10).</summary>
    NotFound
}
