using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Domain.Entities;

public sealed class NotificationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_SetsEveryField()
    {
        var userId = Guid.NewGuid();

        var notification = Notification.Create(
            userId, NotificationType.MaterialAdded, "{\"count\":1}", Now, "material:1", "dedup:1");

        Assert.NotEqual(Guid.Empty, notification.Id);
        Assert.Equal(userId, notification.UserId);
        Assert.Equal(NotificationType.MaterialAdded, notification.Type);
        Assert.Equal("{\"count\":1}", notification.PayloadJson);
        Assert.Equal("material:1", notification.CombineKey);
        Assert.Equal("dedup:1", notification.DedupKey);
        Assert.Equal(Now, notification.CreatedAt);
        Assert.Null(notification.ReadAt);
        Assert.False(notification.IsRead);
    }

    [Fact]
    public void Create_EmptyUser_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => Notification.Create(Guid.Empty, NotificationType.DailyDigest, "{}", Now));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void Create_UndefinedType_Throws(int type)
    {
        Assert.Throws<ArgumentException>(
            () => Notification.Create(Guid.NewGuid(), (NotificationType)type, "{}", Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankPayload_Throws(string payload)
    {
        Assert.Throws<ArgumentException>(
            () => Notification.Create(Guid.NewGuid(), NotificationType.DailyDigest, payload, Now));
    }

    [Fact]
    public void Create_PayloadAtTheMaximum_IsAllowed_AndOneOverThrows()
    {
        var atMax = new string('a', Notification.PayloadMaxLength);

        Notification.Create(Guid.NewGuid(), NotificationType.DailyDigest, atMax, Now);
        Assert.Throws<ArgumentException>(
            () => Notification.Create(Guid.NewGuid(), NotificationType.DailyDigest, atMax + "a", Now));
    }

    [Fact]
    public void Create_KeysAtTheMaximum_AreAllowed_AndOneOverThrows()
    {
        var combine = new string('c', Notification.CombineKeyMaxLength);
        var dedup = new string('d', Notification.DedupKeyMaxLength);

        Notification.Create(Guid.NewGuid(), NotificationType.MaterialAdded, "{}", Now, combine, dedup);

        Assert.Throws<ArgumentException>(
            () => Notification.Create(Guid.NewGuid(), NotificationType.MaterialAdded, "{}", Now, combine + "c"));
        Assert.Throws<ArgumentException>(
            () => Notification.Create(Guid.NewGuid(), NotificationType.DailyDigest, "{}", Now, dedupKey: dedup + "d"));
        Assert.Throws<ArgumentException>(
            () => Notification.Create(Guid.NewGuid(), NotificationType.DailyDigest, "{}", Now, dedupKey: string.Empty));
    }

    [Fact]
    public void MarkRead_SetsReadAtOnce()
    {
        var notification = Notification.Create(Guid.NewGuid(), NotificationType.DailyDigest, "{}", Now);

        notification.MarkRead(Now.AddMinutes(1));
        notification.MarkRead(Now.AddMinutes(2));

        Assert.Equal(Now.AddMinutes(1), notification.ReadAt);
        Assert.True(notification.IsRead);
    }

    [Fact]
    public void ReplacePayload_Unread_Replaces()
    {
        var notification = Notification.Create(Guid.NewGuid(), NotificationType.MaterialAdded, "{\"count\":1}", Now, "k");

        notification.ReplacePayload("{\"count\":2}");

        Assert.Equal("{\"count\":2}", notification.PayloadJson);
    }

    [Fact]
    public void ReplacePayload_Read_Throws()
    {
        var notification = Notification.Create(Guid.NewGuid(), NotificationType.MaterialAdded, "{\"count\":1}", Now, "k");
        notification.MarkRead(Now);

        Assert.Throws<InvalidOperationException>(() => notification.ReplacePayload("{\"count\":2}"));
        Assert.Equal("{\"count\":1}", notification.PayloadJson);
    }

    [Fact]
    public void ReplacePayload_Oversized_Throws()
    {
        var notification = Notification.Create(Guid.NewGuid(), NotificationType.MaterialAdded, "{}", Now, "k");

        Assert.Throws<ArgumentException>(
            () => notification.ReplacePayload(new string('a', Notification.PayloadMaxLength + 1)));
    }
}
