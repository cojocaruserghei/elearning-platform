using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;

public sealed record GetLiveClassroomResult(
    bool Succeeded,
    GetLiveClassroomError? Error,
    LiveClassroom? Classroom,
    CourseSession? Session,
    string? CourseTitle,
    bool IsModerator = false,
    bool IsRecording = false,
    bool IsCourseTeacher = false)
{
    public static GetLiveClassroomResult Success(
        LiveClassroom classroom,
        CourseSession session,
        string courseTitle,
        bool isModerator = false,
        bool isRecording = false,
        bool isCourseTeacher = false)
        => new(true, null, classroom, session, courseTitle, isModerator, isRecording, isCourseTeacher);

    public static GetLiveClassroomResult Failure(
        GetLiveClassroomError error)
        => new(false, error, null, null, null);
}
