using EducationPlatform.Domain.Entities;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class NotificationPreferencesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_SetsTheChoiceAndTime()
    {
        var userId = Guid.NewGuid();

        var preferences = NotificationPreferences.Create(userId, false, Now);

        Assert.Equal(userId, preferences.UserId);
        Assert.False(preferences.EmailNotificationsEnabled);
        Assert.Equal(Now, preferences.UpdatedAt);
    }

    [Fact]
    public void Create_EmptyUser_Throws()
    {
        Assert.Throws<ArgumentException>(() => NotificationPreferences.Create(Guid.Empty, true, Now));
    }

    [Fact]
    public void SetEmailNotifications_ChangesValueAndTime()
    {
        var preferences = NotificationPreferences.Create(Guid.NewGuid(), true, Now);

        preferences.SetEmailNotifications(false, Now.AddDays(1));

        Assert.False(preferences.EmailNotificationsEnabled);
        Assert.Equal(Now.AddDays(1), preferences.UpdatedAt);
    }

    [Fact]
    public void SetEmailNotifications_SameValue_StillMovesTheTime()
    {
        var preferences = NotificationPreferences.Create(Guid.NewGuid(), false, Now);

        preferences.SetEmailNotifications(false, Now.AddHours(3));

        Assert.False(preferences.EmailNotificationsEnabled);
        Assert.Equal(Now.AddHours(3), preferences.UpdatedAt);
    }
}
