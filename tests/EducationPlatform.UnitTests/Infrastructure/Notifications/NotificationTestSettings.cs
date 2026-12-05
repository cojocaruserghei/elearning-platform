using EducationPlatform.Infrastructure.Notifications;

namespace EducationPlatform.UnitTests.Infrastructure.Notifications;

internal static class NotificationTestSettings
{
    // Test-only keys: 32 bytes each, never used outside these tests.
    public const string KeyOne = "AQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQE=";
    public const string KeyTwo = "AgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgI=";

    public static NotificationSettings With(params (int Id, string Secret)[] keys) => new()
    {
        ApiPublicBaseUrl = "https://api.example.com",
        Unsubscribe = new UnsubscribeSettings
        {
            Keys = keys.Select(key => new UnsubscribeKey { Id = key.Id, Secret = key.Secret }).ToList()
        }
    };
}
