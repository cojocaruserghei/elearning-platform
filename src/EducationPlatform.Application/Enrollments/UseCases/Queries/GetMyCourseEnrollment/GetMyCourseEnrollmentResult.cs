using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyCourseEnrollment;

public sealed record GetMyCourseEnrollmentResult(
    Enrollment? Enrollment,
    GetMyCourseEnrollmentError? Error)
{
    public bool Succeeded => Enrollment is not null;

    public static GetMyCourseEnrollmentResult Success(Enrollment enrollment) =>
        new(enrollment, null);

    public static GetMyCourseEnrollmentResult Failure(GetMyCourseEnrollmentError error) =>
        new(null, error);
}
