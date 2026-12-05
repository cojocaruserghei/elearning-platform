namespace EducationPlatform.Application.Enrollments.UseCases.Commands.LiftEnrollmentBlock;

public sealed record LiftEnrollmentBlockResult(LiftEnrollmentBlockError? Error)
{
    public bool Succeeded => Error is null;

    public static LiftEnrollmentBlockResult Success() => new((LiftEnrollmentBlockError?)null);

    public static LiftEnrollmentBlockResult Failure(LiftEnrollmentBlockError error) => new(error);
}
