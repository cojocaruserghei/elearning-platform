namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;

public sealed record RemoveClassroomParticipantResult(
    bool Succeeded,
    RemoveClassroomParticipantError? Error,
    bool HandWasLowered,
    bool MediaGrantWasRevoked)
{
    public static RemoveClassroomParticipantResult Success(bool handWasLowered, bool mediaGrantWasRevoked) =>
        new(true, null, handWasLowered, mediaGrantWasRevoked);

    public static RemoveClassroomParticipantResult Failure(RemoveClassroomParticipantError error) =>
        new(false, error, false, false);
}
