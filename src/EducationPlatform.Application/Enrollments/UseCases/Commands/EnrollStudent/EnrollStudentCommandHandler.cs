using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;
using EducationPlatform.Application.Enrollments.Exceptions;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

public sealed class EnrollStudentCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<EnrollStudentCommand, EnrollStudentResult>
{
    public async Task<EnrollStudentResult> Handle(
        EnrollStudentCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !currentUser.IsInRole("Student"))
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.CourseNotFound);
        }

        if (course.Status != CourseStatus.Published)
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.CourseNotAvailable);
        }

        var studentId = currentUser.UserId.Value;

        var existingEnrollment =
            await enrollmentRepository.GetByCourseAndStudentAsync(
                request.CourseId,
                studentId,
                cancellationToken);

        var now = timeProvider.GetUtcNow();

        if (existingEnrollment is not null)
        {
            if (existingEnrollment.Status == EnrollmentStatus.Active)
            {
                return EnrollStudentResult.Failure(
                    EnrollStudentError.AlreadyEnrolled);
            }

            // FR-006c: only staff can lift a removal block.
            if (existingEnrollment.IsBlocked)
            {
                return EnrollStudentResult.Failure(
                    EnrollStudentError.RemovedByStaff);
            }

            existingEnrollment.Reactivate(now);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return EnrollStudentResult.Success(existingEnrollment);
        }

        var enrollment = Enrollment.Create(
            request.CourseId,
            studentId,
            now);

        await enrollmentRepository.AddAsync(
            enrollment,
            cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateEnrollmentException)
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.AlreadyEnrolled);
        }

        return EnrollStudentResult.Success(enrollment);
    }
}
