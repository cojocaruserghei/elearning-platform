using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SendClassroomMessage;

public sealed record SendClassroomMessageResult(
    bool Succeeded,
    SendClassroomMessageError? Error,
    ClassroomChatMessage? Message)
{
    public static SendClassroomMessageResult Success(
        ClassroomChatMessage message)
        => new(true, null, message);

    public static SendClassroomMessageResult Failure(
        SendClassroomMessageError error)
        => new(false, error, null);
}
