using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Application.Recordings.Services;
using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecording;

/// <summary>The player page header: the recording with its session and course titles.</summary>
public sealed class GetRecordingQueryHandler(RecordingReadAccess readAccess)
    : IRequestHandler<GetRecordingQuery, GetRecordingResult>
{
    public async Task<GetRecordingResult> Handle(GetRecordingQuery request, CancellationToken cancellationToken)
    {
        var read = await readAccess.GetAsync(request.RecordingId, cancellationToken);
        if (read is null)
        {
            return GetRecordingResult.Failure(GetRecordingError.NotFound);
        }

        var recording = read.Recording;

        return GetRecordingResult.Success(
            new RecordingListItem(
                recording.Id,
                read.Context.SessionId,
                read.Context.SessionTitle,
                recording.Status,
                recording.StartedAt,
                recording.EndedAt,
                recording.DurationSeconds),
            read.Course.Id,
            read.Course.Title);
    }
}
