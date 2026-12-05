namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.DeclineInvitation;

public sealed record DeclineInvitationResult(DeclineInvitationError? Error)
{
    public bool Succeeded => Error is null;

    public static DeclineInvitationResult Success() => new((DeclineInvitationError?)null);

    public static DeclineInvitationResult Failure(DeclineInvitationError error) => new(error);
}
