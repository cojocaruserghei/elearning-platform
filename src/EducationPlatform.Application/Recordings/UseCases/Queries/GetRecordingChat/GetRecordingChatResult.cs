namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingChat;

public sealed record RecordingChatMessage(
    Guid Id,
    string SenderDisplayName,
    string Content,
    DateTimeOffset SentAt,
    long OffsetMs);

public sealed record GetRecordingChatResult(
    bool Succeeded,
    GetRecordingChatError? Error,
    DateTimeOffset StartedAt,
    IReadOnlyList<RecordingChatMessage> Messages)
{
    public static GetRecordingChatResult Success(DateTimeOffset startedAt, IReadOnlyList<RecordingChatMessage> messages) =>
        new(true, null, startedAt, messages);

    public static GetRecordingChatResult Failure(GetRecordingChatError error) => new(false, error, default, []);
}
