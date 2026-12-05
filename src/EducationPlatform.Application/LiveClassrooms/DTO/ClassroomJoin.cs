namespace EducationPlatform.Application.LiveClassrooms.DTO;

public sealed record ClassroomJoin(
    ClassroomConnectionToken Connection,
    Guid ParticipantId,
    string DisplayName,
    bool IsModerator,
    bool CanPublishMedia);
