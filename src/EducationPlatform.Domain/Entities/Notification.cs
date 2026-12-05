using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

/// <summary>
/// One in-app notification for one user (spec 011 data-model.md). The payload is display data only, as
/// a JSON object whose shape depends on <see cref="Type"/>.
/// </summary>
public sealed class Notification
{
    public const int PayloadMaxLength = 8000;
    public const int CombineKeyMaxLength = 100;
    public const int DedupKeyMaxLength = 100;

    private Notification()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>The recipient.</summary>
    public Guid UserId { get; private set; }

    public NotificationType Type { get; private set; }

    /// <summary>A JSON object, camelCase.</summary>
    public string PayloadJson { get; private set; } = "{}";

    /// <summary>Set only for combinable types (FR-008).</summary>
    public string? CombineKey { get; private set; }

    /// <summary>Unique when set, for example one digest per user per day (FR-003).</summary>
    public string? DedupKey { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }

    public bool IsRead => ReadAt is not null;

    public static Notification Create(
        Guid userId,
        NotificationType type,
        string payloadJson,
        DateTimeOffset createdAt,
        string? combineKey = null,
        string? dedupKey = null)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("A notification needs a recipient.", nameof(userId));
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException($"Unknown notification type {(int)type}.", nameof(type));
        }

        ValidatePayload(payloadJson);
        ValidateKey(combineKey, CombineKeyMaxLength, nameof(combineKey));
        ValidateKey(dedupKey, DedupKeyMaxLength, nameof(dedupKey));

        return new Notification
        {
            Id = Guid.CreateVersion7(createdAt),
            UserId = userId,
            Type = type,
            PayloadJson = payloadJson,
            CombineKey = combineKey,
            DedupKey = dedupKey,
            CreatedAt = createdAt
        };
    }

    /// <summary>Marks the notification read. Does nothing when it already is.</summary>
    public void MarkRead(DateTimeOffset now)
    {
        ReadAt ??= now;
    }

    /// <summary>Replaces the payload when combining (FR-008). A read notification is never changed.</summary>
    public void ReplacePayload(string payloadJson)
    {
        if (IsRead)
        {
            throw new InvalidOperationException("A read notification can't be changed.");
        }

        ValidatePayload(payloadJson);
        PayloadJson = payloadJson;
    }

    private static void ValidatePayload(string payloadJson)
    {
        if (string.IsNullOrWhiteSpace(payloadJson) || payloadJson.Length > PayloadMaxLength)
        {
            throw new ArgumentException(
                $"The payload is required and at most {PayloadMaxLength} characters.",
                nameof(payloadJson));
        }
    }

    private static void ValidateKey(string? key, int maxLength, string parameterName)
    {
        if (key is not null && (key.Length == 0 || key.Length > maxLength))
        {
            throw new ArgumentException(
                $"The key must be 1 to {maxLength} characters when set.",
                parameterName);
        }
    }
}
