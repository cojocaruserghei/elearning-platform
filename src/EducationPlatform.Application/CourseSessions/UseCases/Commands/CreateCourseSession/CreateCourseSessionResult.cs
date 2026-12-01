using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;

public sealed record CreateCourseSessionResult(
    CourseSession? Session,
    CreateCourseSessionError? Error)
{
    public bool Succeeded => Session is not null;

    public static CreateCourseSessionResult Success(
        CourseSession session)
    {
        return new CreateCourseSessionResult(session, null);
    }

    public static CreateCourseSessionResult Failure(
        CreateCourseSessionError error)
    {
        return new CreateCourseSessionResult(null, error);
    }
}
