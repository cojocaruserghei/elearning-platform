using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.LiveClassrooms.Access;

/// <summary>
/// The current user may use the classroom. Moderators are admins and the course's teacher; everyone else
/// here is an actively enrolled student.
/// </summary>
public sealed record ClassroomAccess(
    LiveClassroom Classroom,
    CourseSession Session,
    Course Course,
    Guid UserId,
    bool IsModerator);

public enum ClassroomAccessError
{
    Forbidden,
    NotFound
}

public sealed record ClassroomAccessResult(
    bool Succeeded,
    ClassroomAccessError? Error,
    ClassroomAccess? Access)
{
    public static ClassroomAccessResult Success(ClassroomAccess access) =>
        new(true, null, access);

    public static ClassroomAccessResult Failure(ClassroomAccessError error) =>
        new(false, error, null);
}
