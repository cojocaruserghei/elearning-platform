namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.AllowClassroomParticipant;

public sealed record AllowClassroomParticipantResult(
    bool Succeeded,
    AllowClassroomParticipantError? Error,
    bool WasBlocked)
{
    public static AllowClassroomParticipantResult Success(bool wasBlocked) =>
        new(true, null, wasBlocked);

    public static AllowClassroomParticipantResult Failure(AllowClassroomParticipantError error) =>
        new(false, error, false);
}
