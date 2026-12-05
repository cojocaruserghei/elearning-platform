namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.SetParticipantMediaPermission;

public enum SetParticipantMediaPermissionError
{
    Forbidden,
    NotFound,
    ClassroomClosed,
    ParticipantNotStudent
}
