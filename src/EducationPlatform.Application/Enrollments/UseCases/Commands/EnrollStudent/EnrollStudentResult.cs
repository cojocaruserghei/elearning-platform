using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

public sealed record EnrollStudentResult(
    Enrollment? Enrollment,
    EnrollStudentError? Error)
{
    public bool Succeeded => Enrollment is not null;

    public static EnrollStudentResult Success(Enrollment enrollment) =>
        new(enrollment, null);

    public static EnrollStudentResult Failure(EnrollStudentError error) =>
        new(null, error);
}
