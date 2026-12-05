using System.Text.Json;
using System.Text.Json.Serialization;

namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>How payloads are stored (spec 011 research R4): camelCase JSON, nulls left out.</summary>
public static class NotificationPayloads
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static string Serialize(object payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return JsonSerializer.Serialize(payload, payload.GetType(), JsonOptions);
    }

    /// <summary>Trims <paramref name="value"/> and cuts it to <paramref name="maxLength"/>; blank becomes null.</summary>
    public static string? Cut(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    /// <summary>Like <see cref="Cut"/>, for a value that must be present.</summary>
    public static string CutRequired(string value, int maxLength) => Cut(value, maxLength) ?? string.Empty;
}
