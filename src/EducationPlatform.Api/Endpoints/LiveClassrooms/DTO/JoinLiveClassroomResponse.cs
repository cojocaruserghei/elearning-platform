namespace EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;

public sealed record JoinLiveClassroomResponse(
    string ServerUrl,
    string AccessToken,
    DateTimeOffset ExpiresAt,
    Guid ParticipantId,
    string DisplayName,
    bool IsModerator,
    bool CanPublishMedia);
