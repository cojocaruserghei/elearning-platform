namespace EducationPlatform.Application.Courses.Interfaces;

public interface ITeacherValidator
{
    Task<bool> IsActiveTeacherAsync(
        Guid teacherId,
        CancellationToken cancellationToken = default);
}
