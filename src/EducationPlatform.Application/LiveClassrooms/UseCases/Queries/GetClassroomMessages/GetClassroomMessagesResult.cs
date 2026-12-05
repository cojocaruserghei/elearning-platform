using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;

public sealed record GetClassroomMessagesResult(
    bool Succeeded,
    GetClassroomMessagesError? Error,
    IReadOnlyList<ClassroomChatMessage> Messages)
{
    public static GetClassroomMessagesResult Success(
        IReadOnlyList<ClassroomChatMessage> messages)
        => new(true, null, messages);

    public static GetClassroomMessagesResult Failure(
        GetClassroomMessagesError error)
        => new(false, error, []);
}
