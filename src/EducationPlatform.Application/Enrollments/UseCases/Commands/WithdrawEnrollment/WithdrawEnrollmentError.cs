namespace EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;

public enum WithdrawEnrollmentError
{
    Forbidden,
    NotFound,
    AlreadyWithdrawn,
    CourseArchived
}
