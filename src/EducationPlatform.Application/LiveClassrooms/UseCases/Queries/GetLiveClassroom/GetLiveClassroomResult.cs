using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;

public sealed record GetLiveClassroomResult(
    bool IsSuccess,
    GetLiveClassroomError? Error,
    LiveClassroom? Classroom,
    CourseSession? Session,
    string? CourseTitle)
{
    public static GetLiveClassroomResult Success(
        LiveClassroom classroom,
        CourseSession session,
        string courseTitle)
        => new(true, null, classroom, session, courseTitle);

    public static GetLiveClassroomResult Failure(
        GetLiveClassroomError error)
        => new(false, error, null, null, null);
}
