using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;

public sealed class WithdrawEnrollmentCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ICourseClassroomEvictor classroomEvictor)
    : IRequestHandler<WithdrawEnrollmentCommand, WithdrawEnrollmentResult>
{
    public async Task<WithdrawEnrollmentResult> Handle(
        WithdrawEnrollmentCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !currentUser.IsInRole("Student"))
        {
            return WithdrawEnrollmentResult.Failure(
                WithdrawEnrollmentError.Forbidden);
        }

        var enrollment =
            await enrollmentRepository.GetByCourseAndStudentAsync(
                request.CourseId,
                currentUser.UserId.Value,
                cancellationToken);

        if (enrollment is null)
        {
            return WithdrawEnrollmentResult.Failure(
                WithdrawEnrollmentError.NotFound);
        }

        // FR-006a: the enrollment is the student's record of a finished course.
        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course?.Status == CourseStatus.Archived)
        {
            return WithdrawEnrollmentResult.Failure(
                WithdrawEnrollmentError.CourseArchived);
        }

        if (enrollment.Status != EnrollmentStatus.Active)
        {
            return WithdrawEnrollmentResult.Failure(
                WithdrawEnrollmentError.AlreadyWithdrawn);
        }

        enrollment.Withdraw(timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 017 research R6: a live class of the course no longer lets them stay.
        await classroomEvictor.EvictStudentAsync(enrollment.CourseId, enrollment.StudentId, cancellationToken);

        return WithdrawEnrollmentResult.Success(enrollment);
    }
}
