
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;
using MediatR;

namespace EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;

public sealed class CreateCourseCommandHandler(
    ICurrentUser currentUser,
    ITeacherValidator teacherValidator,
    ICourseRepository courseRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<CreateCourseCommand, CreateCourseResult>
{
    public async Task<CreateCourseResult> Handle(
        CreateCourseCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return CreateCourseResult.Failure(
                CreateCourseError.Forbidden);
        }

        Guid teacherId;

        if (currentUser.IsInRole("Admin"))
        {
            if (request.TeacherId is null ||
                request.TeacherId == Guid.Empty)
            {
                return CreateCourseResult.Failure(
                    CreateCourseError.TeacherRequired);
            }

            teacherId = request.TeacherId.Value;
        }
        else if (currentUser.IsInRole("Teacher"))
        {
            if (request.TeacherId is not null)
            {
                return CreateCourseResult.Failure(
                    CreateCourseError.TeacherAssignmentNotAllowed);
            }

            teacherId = currentUser.UserId.Value;
        }
        else
        {
            return CreateCourseResult.Failure(
                CreateCourseError.Forbidden);
        }

        if (!await teacherValidator.IsActiveTeacherAsync(
                teacherId, cancellationToken))
        {
            return CreateCourseResult.Failure(
                CreateCourseError.InvalidTeacher);
        }

        var now = timeProvider.GetUtcNow();

        var course = Course.Create(
            request.Title,
            request.Description,
            teacherId,
            now);

        await courseRepository.AddAsync(course, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateCourseResult.Success(course);
    }
}
