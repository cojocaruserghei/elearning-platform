using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.RemoveStudentFromCourse;

/// <summary>
/// FR-006b and FR-006c: the owning teacher or an admin withdraws a student's Active enrollment and blocks
/// them from enrolling again by themselves. The same rules as a student's own withdrawal apply.
/// </summary>
public sealed class RemoveStudentFromCourseCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ICourseClassroomEvictor classroomEvictor)
    : IRequestHandler<RemoveStudentFromCourseCommand, RemoveStudentFromCourseResult>
{
    public async Task<RemoveStudentFromCourseResult> Handle(
        RemoveStudentFromCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !(currentUser.IsInRole("Admin") || currentUser.IsInRole("Teacher")))
        {
            return RemoveStudentFromCourseResult.Failure(
                RemoveStudentFromCourseError.Forbidden);
        }

        var userId = currentUser.UserId.Value;

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return RemoveStudentFromCourseResult.Failure(
                RemoveStudentFromCourseError.CourseNotFound);
        }

        if (!currentUser.IsInRole("Admin") && course.TeacherId != userId)
        {
            return RemoveStudentFromCourseResult.Failure(
                RemoveStudentFromCourseError.Forbidden);
        }

        var enrollment = await enrollmentRepository.GetByCourseAndStudentAsync(
            request.CourseId,
            request.StudentId,
            cancellationToken);

        if (enrollment is null)
        {
            return RemoveStudentFromCourseResult.Failure(
                RemoveStudentFromCourseError.EnrollmentNotFound);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return RemoveStudentFromCourseResult.Failure(
                RemoveStudentFromCourseError.CourseArchived);
        }

        if (enrollment.Status != EnrollmentStatus.Active)
        {
            return RemoveStudentFromCourseResult.Failure(
                RemoveStudentFromCourseError.AlreadyWithdrawn);
        }

        enrollment.RemoveByStaff(userId, timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 017 research R6: a live class of the course no longer lets them stay.
        await classroomEvictor.EvictStudentAsync(course.Id, enrollment.StudentId, cancellationToken);

        return RemoveStudentFromCourseResult.Success();
    }
}
