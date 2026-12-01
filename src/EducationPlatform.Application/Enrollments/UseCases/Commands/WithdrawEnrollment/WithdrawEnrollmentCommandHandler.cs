using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;

public sealed class WithdrawEnrollmentCommandHandler(
    ICurrentUser currentUser,
    IEnrollmentRepository enrollmentRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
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

        if (enrollment.Status != EnrollmentStatus.Active)
        {
            return WithdrawEnrollmentResult.Failure(
                WithdrawEnrollmentError.AlreadyWithdrawn);
        }

        enrollment.Withdraw(timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return WithdrawEnrollmentResult.Success(enrollment);
    }
}
