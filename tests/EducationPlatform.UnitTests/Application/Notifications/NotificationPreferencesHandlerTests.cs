using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Notifications.UseCases.Commands.Unsubscribe;
using EducationPlatform.Application.Notifications.UseCases.Commands.UpdateNotificationPreferences;
using EducationPlatform.Application.Notifications.UseCases.Queries.GetNotificationPreferences;
using EducationPlatform.Domain.Entities;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>US4: reading and changing the email choice, and unsubscribing with a link (FR-005, FR-006).</summary>
public sealed class NotificationPreferencesHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid userId = Guid.NewGuid();
    private readonly Mock<ICurrentUser> currentUser = new();
    private readonly FakePreferencesStore store = new();
    private readonly FakeRecipientDirectory directory = new();
    private readonly TestClock clock = new(Now);

    public NotificationPreferencesHandlerTests()
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(true);
        currentUser.SetupGet(user => user.UserId).Returns(userId);
    }

    [Fact]
    public async Task Get_NoRow_IsOnAndNeverChanged()
    {
        var result = await GetHandler().Handle(new GetNotificationPreferencesQuery(), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.True(result.EmailNotificationsEnabled);
        Assert.Null(result.UpdatedAt);
    }

    [Fact]
    public async Task Get_Row_ReturnsTheChoiceAndItsTime()
    {
        store.Saved[userId] = NotificationPreferences.Create(userId, false, Now.AddDays(-1));

        var result = await GetHandler().Handle(new GetNotificationPreferencesQuery(), CancellationToken.None);

        Assert.False(result.EmailNotificationsEnabled);
        Assert.Equal(Now.AddDays(-1), result.UpdatedAt);
    }

    [Fact]
    public async Task Get_Anonymous_IsForbidden()
    {
        currentUser.SetupGet(user => user.IsAuthenticated).Returns(false);

        var result = await GetHandler().Handle(new GetNotificationPreferencesQuery(), CancellationToken.None);

        Assert.Equal(GetNotificationPreferencesError.Forbidden, result.Error);
    }

    [Fact]
    public async Task Update_FirstChange_CreatesTheRow()
    {
        var result = await UpdateHandler().Handle(new UpdateNotificationPreferencesCommand(false), CancellationToken.None);

        Assert.True(result.Succeeded);
        var row = store.Saved[userId];
        Assert.False(row.EmailNotificationsEnabled);
        Assert.Equal(Now, row.UpdatedAt);
    }

    [Fact]
    public async Task Update_ExistingRow_SetsTheChoiceAndTime()
    {
        store.Saved[userId] = NotificationPreferences.Create(userId, false, Now.AddDays(-3));

        await UpdateHandler().Handle(new UpdateNotificationPreferencesCommand(true), CancellationToken.None);

        Assert.True(store.Saved[userId].EmailNotificationsEnabled);
        Assert.Equal(Now, store.Saved[userId].UpdatedAt);
    }

    [Fact]
    public async Task Update_RacingFirstChange_UpdatesTheOtherRequestsRow()
    {
        store.RaceOnFirstAdd = NotificationPreferences.Create(userId, true, Now.AddSeconds(-1));

        var result = await UpdateHandler().Handle(new UpdateNotificationPreferencesCommand(false), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.False(store.Saved[userId].EmailNotificationsEnabled);
        Assert.Equal(Now, store.Saved[userId].UpdatedAt);
    }

    [Fact]
    public async Task Update_Anonymous_IsForbidden_AndSavesNothing()
    {
        currentUser.SetupGet(user => user.UserId).Returns((Guid?)null);

        var result = await UpdateHandler().Handle(new UpdateNotificationPreferencesCommand(false), CancellationToken.None);

        Assert.Equal(UpdateNotificationPreferencesError.Forbidden, result.Error);
        Assert.Equal(0, store.Saves);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(null, false)]
    public void UpdateValidator_RequiresTheField(bool? value, bool valid)
    {
        var result = new UpdateNotificationPreferencesCommandValidator().Validate(new UpdateNotificationPreferencesCommand(value));

        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public async Task Unsubscribe_ValidToken_TurnsEmailOff()
    {
        var user = directory.Add("Ana");

        var result = await UnsubscribeHandler().Handle(new UnsubscribeCommand(user.UserId.ToString("N")), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.False(store.Saved[user.UserId].EmailNotificationsEnabled);
        Assert.Equal(Now, store.Saved[user.UserId].UpdatedAt);
    }

    [Fact]
    public async Task Unsubscribe_AlreadyOff_IsSuccess()
    {
        var user = directory.Add("Ana");
        store.Saved[user.UserId] = NotificationPreferences.Create(user.UserId, false, Now.AddDays(-1));

        var result = await UnsubscribeHandler().Handle(new UnsubscribeCommand(user.UserId.ToString("N")), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.False(store.Saved[user.UserId].EmailNotificationsEnabled);
    }

    [Fact]
    public async Task Unsubscribe_UserNoLongerExists_IsSuccess_AndSavesNothing()
    {
        var result = await UnsubscribeHandler().Handle(new UnsubscribeCommand(Guid.NewGuid().ToString("N")), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Empty(store.Saved);
        Assert.Equal(0, store.Saves);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-token")]
    public async Task Unsubscribe_InvalidToken_ChangesNothing(string? token)
    {
        directory.Add("Ana");

        var result = await UnsubscribeHandler().Handle(new UnsubscribeCommand(token), CancellationToken.None);

        Assert.Equal(UnsubscribeError.InvalidToken, result.Error);
        Assert.Empty(store.Saved);
        Assert.Equal(0, store.Saves);
    }

    private GetNotificationPreferencesQueryHandler GetHandler() => new(currentUser.Object, store);

    private UpdateNotificationPreferencesCommandHandler UpdateHandler() => new(currentUser.Object, store, store, clock);

    private UnsubscribeCommandHandler UnsubscribeHandler() =>
        new(new FakeUnsubscribeLinks(), directory, store, store, clock);
}
