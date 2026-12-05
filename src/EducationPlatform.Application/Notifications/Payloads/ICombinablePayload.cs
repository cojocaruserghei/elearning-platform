using System.Text.Json;

namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// A payload that can be folded into an unread notification of the same type and combine key
/// (FR-008, research R7).
/// </summary>
public interface ICombinablePayload
{
    /// <summary>Returns the payload to store after adding this one to <paramref name="existing"/>.</summary>
    object CombineWith(JsonElement existing);
}
