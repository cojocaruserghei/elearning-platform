namespace EducationPlatform.Application.LiveClassrooms.DTO;

public sealed record RaisedHand(
    Guid UserId,
    string DisplayName,
    DateTimeOffset RaisedAt);
