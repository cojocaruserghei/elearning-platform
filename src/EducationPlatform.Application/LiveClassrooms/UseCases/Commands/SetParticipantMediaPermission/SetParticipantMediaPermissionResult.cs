namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SetParticipantMediaPermission;

/// <param name="GrantedParticipantIds">Every student allowed to publish after the change.</param>
public sealed record SetParticipantMediaPermissionResult(
    bool Succeeded,
    SetParticipantMediaPermissionError? Error,
    IReadOnlyCollection<Guid> GrantedParticipantIds)
{
    public static SetParticipantMediaPermissionResult Success(IReadOnlyCollection<Guid> grantedParticipantIds) =>
        new(true, null, grantedParticipantIds);

    public static SetParticipantMediaPermissionResult Failure(SetParticipantMediaPermissionError error) =>
        new(false, error, []);
}
