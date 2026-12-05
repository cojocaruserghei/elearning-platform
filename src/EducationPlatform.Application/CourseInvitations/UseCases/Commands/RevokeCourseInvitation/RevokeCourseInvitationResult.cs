namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.RevokeCourseInvitation;

public sealed record RevokeCourseInvitationResult(RevokeCourseInvitationError? Error)
{
    public bool Succeeded => Error is null;

    public static RevokeCourseInvitationResult Success() => new((RevokeCourseInvitationError?)null);

    public static RevokeCourseInvitationResult Failure(RevokeCourseInvitationError error) => new(error);
}
