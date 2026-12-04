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
    public async Task<ReassignCourseTeacherResult> Handle(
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
