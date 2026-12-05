namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.RemoveClassroomParticipant;

public enum RemoveClassroomParticipantError
{
    Forbidden,
    NotFound,
    ClassroomClosed,
    ParticipantNotFound,
    CannotRemoveModerator
}
