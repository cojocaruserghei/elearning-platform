using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.ReassignCourseTeacher;

/// <summary>
/// Admin-only: moves a Draft or Published course to another active Teacher (FR-006b). The previous
/// teacher loses access; sessions and enrollments stay with the course.
/// </summary>
public sealed class ReassignCourseTeacherCommandHandler(
    IUnitOfWork unitOfWork,
    ICourseRepository courseRepository,
    ITeacherValidator teacherValidator,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<ReassignCourseTeacherCommand, ReassignCourseTeacherResult>
{
    private const int Attempts = 2;

    /// <summary>
    /// Runs the change, and once more after re-reading the course when a concurrent write (for example a
    /// finishing cover job) changed it first (019 research R7).
    /// </summary>
    public async Task<ReassignCourseTeacherResult> Handle(
        ReassignCourseTeacherCommand request,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await HandleOnceAsync(request, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < Attempts)
            {
                unitOfWork.DiscardChanges();
            }
        }
    }

    private async Task<ReassignCourseTeacherResult> HandleOnceAsync(
        ReassignCourseTeacherCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !currentUser.IsInRole("Admin"))
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (course is null)
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.NotFound);
        }

        if (course.Status == CourseStatus.Archived)
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.Archived);
        }

        if (!await teacherValidator.IsActiveTeacherAsync(
                request.TeacherId,
                cancellationToken))
        {
            return ReassignCourseTeacherResult.Failure(
                ReassignCourseTeacherError.InvalidTeacher);
        }

        course.ReassignTeacher(
            request.TeacherId,
            timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ReassignCourseTeacherResult.Success(course);
    }
}
