using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.JoinLiveClassroom;

public sealed record JoinLiveClassroomResult(
    bool IsSuccess,
    JoinLiveClassroomError? Error,
    ClassroomConnectionToken? Connection)
{
    public static JoinLiveClassroomResult Success(
        ClassroomConnectionToken connection)
        => new(true, null, connection);

    public static JoinLiveClassroomResult Failure(
        JoinLiveClassroomError error)
        => new(false, error, null);
}
