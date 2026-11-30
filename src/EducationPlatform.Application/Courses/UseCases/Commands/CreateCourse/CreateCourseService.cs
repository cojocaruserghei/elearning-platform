using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;

public sealed class CreateCourseService(
    ICurrentUser currentUser,
    ITeacherValidator teacherValidator,
    ICourseRepository courseRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<CreateCourseResult> ExecuteAsync(
        CreateCourseCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return CreateCourseResult.Failure(
                "Authentication is required.");
        }

        Guid teacherId;

        if (currentUser.IsInRole("Admin"))
        {
            if (command.TeacherId is null ||
                command.TeacherId == Guid.Empty)
            {
                return CreateCourseResult.Failure(
                    "An administrator must specify a teacher.");
            }

            teacherId = command.TeacherId.Value;
        }
        else if (currentUser.IsInRole("Teacher"))
        {
            if (command.TeacherId is not null)
            {
                return CreateCourseResult.Failure(
                    "Teachers cannot assign courses to other users.");
            }

            teacherId = currentUser.UserId.Value;
        }
        else
        {
            return CreateCourseResult.Failure(
                "You are not authorized to create courses.");
        }

        if (!await teacherValidator.IsActiveTeacherAsync(
                teacherId, cancellationToken))
        {
            return CreateCourseResult.Failure(
                "The assigned teacher does not exist, is inactive, or does not have the Teacher role.");
        }

        var now = timeProvider.GetUtcNow();

        var course = Course.Create(
            command.Title,
            command.Description,
            teacherId,
            now);

        await courseRepository.AddAsync(course, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateCourseResult.Success(course);
    }
}
