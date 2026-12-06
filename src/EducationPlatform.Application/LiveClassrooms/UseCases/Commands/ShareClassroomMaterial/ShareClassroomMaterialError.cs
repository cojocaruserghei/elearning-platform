namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;

/// <summary>017 contracts/classroom-hub.md "ShareMaterial rules".</summary>
public enum ShareClassroomMaterialError
{
    Forbidden,
    NotFound,
    ClassroomClosed,
    MaterialNotFound,
    MaterialInOtherCourse,
    MaterialRejected,
    MaterialNotReady,
    MessageTooLong
}
