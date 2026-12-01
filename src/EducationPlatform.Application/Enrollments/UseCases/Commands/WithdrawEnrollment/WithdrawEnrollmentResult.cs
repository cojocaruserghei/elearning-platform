using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;

public sealed record WithdrawEnrollmentResult(
    Enrollment? Enrollment,
    WithdrawEnrollmentError? Error)
{
    public bool Succeeded => Enrollment is not null;

    public static WithdrawEnrollmentResult Success(Enrollment enrollment) =>
        new(enrollment, null);

    public static WithdrawEnrollmentResult Failure(
        WithdrawEnrollmentError error) =>
        new(null, error);
}
