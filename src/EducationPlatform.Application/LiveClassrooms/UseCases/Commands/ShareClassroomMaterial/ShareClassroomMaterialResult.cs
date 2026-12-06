using EducationPlatform.Application.LiveClassrooms.DTO;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;

public sealed record ShareClassroomMaterialResult(
    bool Succeeded,
    ShareClassroomMaterialError? Error,
    ClassroomChatMessage? Message)
{
    public static ShareClassroomMaterialResult Success(ClassroomChatMessage message) => new(true, null, message);

    public static ShareClassroomMaterialResult Failure(ShareClassroomMaterialError error) => new(false, error, null);
}
