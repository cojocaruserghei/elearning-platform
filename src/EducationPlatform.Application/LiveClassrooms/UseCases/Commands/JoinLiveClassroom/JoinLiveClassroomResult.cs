using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;

public sealed record JoinLiveClassroomResult(
    bool Succeeded,
    JoinLiveClassroomError? Error,
    ClassroomJoin? Join)
{
    public static JoinLiveClassroomResult Success(
        ClassroomJoin join)
        => new(true, null, join);

    public static JoinLiveClassroomResult Failure(
        JoinLiveClassroomError error)
        => new(false, error, null);
}
