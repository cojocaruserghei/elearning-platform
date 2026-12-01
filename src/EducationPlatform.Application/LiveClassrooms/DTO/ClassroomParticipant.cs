namespace EducationPlatform.Application.LiveClassrooms.DTO;

public sealed record ClassroomParticipant(
    Guid UserId,
    string DisplayName);
