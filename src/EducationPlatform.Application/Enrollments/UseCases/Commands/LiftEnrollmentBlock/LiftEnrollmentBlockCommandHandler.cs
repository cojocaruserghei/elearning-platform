using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.LiftEnrollmentBlock;

/// <summary>
/// FR-006c: the owning teacher or an admin lets a removed student enroll again. The enrollment stays
/// Withdrawn; the student enrolls again by themselves.
/// </summary>
public sealed class LiftEnrollmentBlockCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<LiftEnrollmentBlockCommand, LiftEnrollmentBlockResult>
{
    public async Task<LiftEnrollmentBlockResult> Handle(
        LiftEnrollmentBlockCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !(currentUser.IsInRole("Admin") || currentUser.IsInRole("Teacher")))
        {
            return LiftEnrollmentBlockResult.Failure(
                LiftEnrollmentBlockError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return LiftEnrollmentBlockResult.Failure(
                LiftEnrollmentBlockError.CourseNotFound);
        }

        if (!currentUser.IsInRole("Admin") && course.TeacherId != currentUser.UserId.Value)
        {
            return LiftEnrollmentBlockResult.Failure(
                LiftEnrollmentBlockError.Forbidden);
        }

        var enrollment = await enrollmentRepository.GetByCourseAndStudentAsync(
            request.CourseId,
            request.StudentId,
            cancellationToken);

        if (enrollment is null)
        {
            return LiftEnrollmentBlockResult.Failure(
                LiftEnrollmentBlockError.EnrollmentNotFound);
        }

        if (!enrollment.IsBlocked)
        {
            return LiftEnrollmentBlockResult.Failure(
                LiftEnrollmentBlockError.NotBlocked);
        }

        enrollment.LiftRemovalBlock();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return LiftEnrollmentBlockResult.Success();
    }
}
