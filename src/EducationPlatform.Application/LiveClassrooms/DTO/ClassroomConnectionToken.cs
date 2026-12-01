namespace EducationPlatform.Application.LiveClassrooms.DTO;

public sealed record ClassroomConnectionToken(
    string ServerUrl,
    string AccessToken,
    DateTimeOffset ExpiresAt);
