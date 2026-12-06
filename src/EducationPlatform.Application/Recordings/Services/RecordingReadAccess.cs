using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Recordings.Services;

/// <summary>
/// A recording for one of its course's readers (research R10): null when it is missing, Deleted, or the
/// caller isn't a reader, so every case looks the same (404).
/// </summary>
public sealed class RecordingReadAccess(
    ISessionRecordingRepository recordings,
    CourseContentAccess contentAccess)
{
    public async Task<RecordingReadContext?> GetAsync(Guid recordingId, CancellationToken cancellationToken)
    {
        var context = await recordings.GetContextAsync(recordingId, cancellationToken);
        if (context is null || context.Recording.Status == RecordingStatus.Deleted)
        {
            return null;
        }

        var access = await contentAccess.ForReadAsync(context.CourseId, cancellationToken);
        return access.Succeeded && access.Course is { } course
            ? new RecordingReadContext(context, course)
            : null;
    }
}

public sealed record RecordingReadContext(RecordingContext Context, Course Course)
{
    public SessionRecording Recording => Context.Recording;
}
