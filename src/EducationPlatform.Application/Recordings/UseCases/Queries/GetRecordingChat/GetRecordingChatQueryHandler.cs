using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Services;
using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingChat;

/// <summary>
/// The session classroom's chat for replay (research R9): oldest first, at most
/// <see cref="RecordingOptions.MaxChatMessages"/>, each with its offset from the recording's start
/// (never negative). Allowed for every non-Deleted status.
/// </summary>
public sealed class GetRecordingChatQueryHandler(
    RecordingReadAccess readAccess,
    ISessionRecordingRepository recordings,
    IClassroomMessageRepository messages)
    : IRequestHandler<GetRecordingChatQuery, GetRecordingChatResult>
{
    public async Task<GetRecordingChatResult> Handle(GetRecordingChatQuery request, CancellationToken cancellationToken)
    {
        var read = await readAccess.GetAsync(request.RecordingId, cancellationToken);
        if (read is null)
        {
            return GetRecordingChatResult.Failure(GetRecordingChatError.NotFound);
        }

        var startedAt = read.Recording.StartedAt;
        var session = await recordings.GetSessionInfoAsync(read.Context.SessionId, cancellationToken);
        if (session?.ClassroomId is not { } classroomId)
        {
            return GetRecordingChatResult.Success(startedAt, []);
        }

        var replay = await messages.GetForReplayAsync(classroomId, RecordingOptions.MaxChatMessages, cancellationToken);

        return GetRecordingChatResult.Success(
            startedAt,
            [
                .. replay.Select(message => new RecordingChatMessage(
                    message.Id,
                    message.SenderDisplayName,
                    message.Content,
                    message.SentAt,
                    Math.Max(0, (long)(message.SentAt - startedAt).TotalMilliseconds)))
            ]);
    }
}
