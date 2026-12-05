using System.Text.Json;

namespace EducationPlatform.Api.Endpoints.Notifications.DTO;

/// <summary>
/// One notification (contracts/notifications-api.md). <see cref="Type"/> is the type's name;
/// <see cref="Payload"/> is the stored JSON object as it is.
/// </summary>
public sealed record NotificationResponse(
    Guid Id,
    string Type,
    JsonElement Payload,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);
