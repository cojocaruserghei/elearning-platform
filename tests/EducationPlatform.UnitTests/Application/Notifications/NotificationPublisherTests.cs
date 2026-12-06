using System.Text.Json;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;

namespace EducationPlatform.UnitTests.Application.Notifications;

public sealed class NotificationPublisherTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeNotificationRepository repository = new();
    private readonly FakeRecipientDirectory directory = new();
    private readonly RecordingEmailOutbox outbox = new();
    private readonly TestClock clock = new(Now);
    private readonly RecordingJobScheduler jobs = new();

    [Fact]
    public async Task Publish_AddsOneNotificationPerRecipient_WithCamelCasePayload()
    {
        var ana = directory.Add("Ana");
        var ion = directory.Add("Ion");

        await Publisher().PublishAsync(SessionRequest([ana.UserId, ion.UserId]), CancellationToken.None);

        Assert.Equal(2, repository.Rows.Count);
        var row = repository.Rows.Single(r => r.UserId == ana.UserId);
        Assert.Equal(NotificationType.SessionScheduled, row.Type);
        Assert.Equal(Now, row.CreatedAt);
        Assert.Null(row.ReadAt);

        using var payload = JsonDocument.Parse(row.PayloadJson);
        Assert.Equal("Algebra", payload.RootElement.GetProperty("courseTitle").GetString());
        Assert.Equal("Lesson 1", payload.RootElement.GetProperty("sessionTitle").GetString());
        Assert.False(payload.RootElement.TryGetProperty("reason", out _), "Null members are left out.");
    }

    [Fact]
    public async Task Publish_InactiveOrUnknownRecipients_GetNothing()
    {
        var ana = directory.Add("Ana");
        var inactive = Guid.NewGuid();
        directory.Inactive.Add(inactive);

        await Publisher().PublishAsync(
            SessionRequest([ana.UserId, inactive, Guid.NewGuid()], withEmail: true),
            CancellationToken.None);

        Assert.Equal(ana.UserId, Assert.Single(repository.Rows).UserId);
        Assert.Equal(ana.Email, Assert.Single(outbox.Queued).To.Address);
    }

    [Fact]
    public async Task Publish_DuplicateIds_GiveOneNotification_AndOneLookup()
    {
        var ana = directory.Add("Ana");

        await Publisher().PublishAsync(
            SessionRequest([ana.UserId, ana.UserId, Guid.Empty], withEmail: true),
            CancellationToken.None);

        Assert.Single(repository.Rows);
        Assert.Single(outbox.Queued);
        Assert.Equal([ana.UserId], Assert.Single(directory.Calls));
    }

    [Fact]
    public async Task Publish_NoRecipients_DoesNothing()
    {
        await Publisher().PublishAsync(SessionRequest([]), CancellationToken.None);

        Assert.Empty(repository.Rows);
        Assert.Empty(directory.Calls);
    }

    [Fact]
    public async Task Publish_Email_IsQueuedOnlyForThoseWhoWantIt()
    {
        var wants = directory.Add("Ana", emailEnabled: true);
        var optedOut = directory.Add("Ion", emailEnabled: false);

        await Publisher().PublishAsync(
            SessionRequest([wants.UserId, optedOut.UserId], withEmail: true),
            CancellationToken.None);

        Assert.Equal(2, repository.Rows.Count);
        var queued = Assert.Single(outbox.Queued);
        Assert.Equal(wants.Email, queued.To.Address);
        Assert.Equal("Ana", queued.To.DisplayName);
        Assert.Equal(SampleNotificationEmail.TemplateName, queued.Template);
        Assert.Equal(new SampleNotificationEmail("Ana"), queued.Message);
    }

    [Fact]
    public async Task Publish_WithoutEmail_IsInAppOnly()
    {
        var ana = directory.Add("Ana");

        await Publisher().PublishAsync(SessionRequest([ana.UserId], withEmail: false), CancellationToken.None);

        Assert.Single(repository.Rows);
        Assert.Empty(outbox.Queued);
    }

    [Fact]
    public async Task Publish_Email_CarriesBothUnsubscribeUrls()
    {
        var ana = directory.Add("Ana");

        await Publisher().PublishAsync(SessionRequest([ana.UserId], withEmail: true), CancellationToken.None);

        var options = Assert.Single(outbox.Queued).Options!;
        Assert.Equal($"https://api.example.com/api/notifications/unsubscribe?token={ana.UserId:N}", options.UnsubscribeUrl!.AbsoluteUri);
        Assert.Equal($"https://app.example.com/unsubscribe?token={ana.UserId:N}", options.UnsubscribePageUrl!.AbsoluteUri);
    }

    [Theory]
    [InlineData("ro", "ro")]
    [InlineData(null, null)]
    public async Task Publish_Email_UsesThePreferredLanguage(string? preferred, string? expected)
    {
        var ana = directory.Add("Ana", language: preferred);

        await Publisher().PublishAsync(SessionRequest([ana.UserId], withEmail: true), CancellationToken.None);

        // A null language is English in the outbox (009 EmailLanguages).
        Assert.Equal(expected, Assert.Single(outbox.Queued).Options!.Language);
    }

    [Fact]
    public async Task Publish_RefusedAddress_KeepsTheNotificationAndSkipsTheEmail()
    {
        var bad = directory.Add("Bad", email: "bad@example.invalid");
        var good = directory.Add("Good");

        await Publisher().PublishAsync(SessionRequest([bad.UserId, good.UserId], withEmail: true), CancellationToken.None);

        Assert.Equal(2, repository.Rows.Count);
        Assert.Equal(good.Email, Assert.Single(outbox.Queued).To.Address);
    }

    [Fact]
    public async Task Publish_DedupKey_IsSetPerRecipient()
    {
        var ana = directory.Add("Ana");

        await Publisher().PublishAsync(
            new NotificationRequest(
                NotificationType.DailyDigest,
                [ana.UserId],
                new DailyDigestPayload("2026-12-05", [], []),
                DedupKey: recipient => $"digest:{recipient.UserId}:2026-12-05"),
            CancellationToken.None);

        Assert.Equal($"digest:{ana.UserId}:2026-12-05", Assert.Single(repository.Rows).DedupKey);
    }

    [Fact]
    public async Task Publish_CombineKey_WithinFiveMinutesOfTheFirst_UpdatesTheSameRow()
    {
        var ana = directory.Add("Ana");
        var publisher = Publisher();

        await publisher.PublishAsync(MaterialRequest(ana.UserId, 2, "Notes"), CancellationToken.None);
        clock.Now = Now.AddMinutes(5);
        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Slides"), CancellationToken.None);

        var row = Assert.Single(repository.Rows);
        Assert.Equal(Now, row.CreatedAt);
        using var payload = JsonDocument.Parse(row.PayloadJson);
        Assert.Equal(3, payload.RootElement.GetProperty("count").GetInt32());
        Assert.Equal("Slides", payload.RootElement.GetProperty("latestTitle").GetString());
    }

    [Fact]
    public async Task Publish_CombineKey_AfterTheWindow_AddsANewRow()
    {
        var ana = directory.Add("Ana");
        var publisher = Publisher();

        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Notes"), CancellationToken.None);
        clock.Now = Now.AddMinutes(6);
        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Slides"), CancellationToken.None);

        Assert.Equal(2, repository.Rows.Count);
    }

    [Fact]
    public async Task Publish_CombineKey_NeverChangesAReadNotification()
    {
        var ana = directory.Add("Ana");
        var publisher = Publisher();

        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Notes"), CancellationToken.None);
        var first = Assert.Single(repository.Rows);
        first.MarkRead(Now.AddMinutes(1));
        var readPayload = first.PayloadJson;

        clock.Now = Now.AddMinutes(2);
        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Slides"), CancellationToken.None);

        Assert.Equal(2, repository.Rows.Count);
        Assert.Equal(readPayload, first.PayloadJson);
    }

    [Fact]
    public async Task Publish_CombineKey_OtherKeyOrUser_IsNotCombined()
    {
        var ana = directory.Add("Ana");
        var ion = directory.Add("Ion");
        var publisher = Publisher();

        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Notes", "material:a"), CancellationToken.None);
        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Notes", "material:b"), CancellationToken.None);
        await publisher.PublishAsync(MaterialRequest(ion.UserId, 1, "Notes", "material:a"), CancellationToken.None);

        Assert.Equal(3, repository.Rows.Count);
    }

    [Fact]
    public async Task Publish_AfterCombineWindow_IsScheduledOncePerNewNotification()
    {
        var ana = directory.Add("Ana");
        var publisher = Publisher();

        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Notes") with { AfterCombineWindow = FollowUp() }, CancellationToken.None);
        clock.Now = Now.AddMinutes(2);
        await publisher.PublishAsync(MaterialRequest(ana.UserId, 1, "Slides") with { AfterCombineWindow = FollowUp() }, CancellationToken.None);

        var (job, runAt) = Assert.Single(jobs.Scheduled);
        var row = Assert.Single(repository.Rows);
        Assert.Equal(new FollowUpJob(row.Id, ana.UserId), job);
        Assert.Equal(Now + NotificationPublisher.CombineWindow, runAt);
    }

    [Fact]
    public async Task Publish_AfterCombineWindowWithoutACombineKey_Throws()
    {
        var ana = directory.Add("Ana");

        await Assert.ThrowsAsync<ArgumentException>(() => Publisher().PublishAsync(
            SessionRequest([ana.UserId]) with { AfterCombineWindow = FollowUp() },
            CancellationToken.None));
    }

    [Fact]
    public void QueueEmail_AddsUnsubscribeLinksAndLanguage()
    {
        var ana = directory.Add("Ana");

        Publisher().QueueEmail(NotificationEmail.Of(new SampleNotificationEmail(ana.DisplayName)), ana);

        var queued = Assert.Single(outbox.Queued);
        Assert.Equal(ana.Email, queued.To.Address);
        Assert.NotNull(queued.Options?.UnsubscribeUrl);
    }

    [Fact]
    public async Task Publish_CombineKeyWithANonCombinablePayload_Throws()
    {
        var ana = directory.Add("Ana");

        await Assert.ThrowsAsync<ArgumentException>(() => Publisher().PublishAsync(
            SessionRequest([ana.UserId]) with { CombineKey = "k" },
            CancellationToken.None));
    }

    private NotificationPublisher Publisher() =>
        new(repository, directory, outbox, new FakeUnsubscribeLinks(), jobs, clock, NullLogger<NotificationPublisher>.Instance);

    private static NotificationRequest SessionRequest(IReadOnlyCollection<Guid> userIds, bool withEmail = false) =>
        new(
            NotificationType.SessionScheduled,
            userIds,
            SessionChangedPayload.Scheduled(Guid.NewGuid(), "Algebra", Guid.NewGuid(), "Lesson 1", Now.AddDays(1), Now.AddDays(1).AddHours(1), null),
            withEmail ? recipient => NotificationEmail.Of(new SampleNotificationEmail(recipient.DisplayName)) : null);

    private static NotificationRequest MaterialRequest(Guid userId, int count, string title, string key = "material:1") =>
        new(
            NotificationType.MaterialAdded,
            [userId],
            MaterialAddedPayload.Create(Guid.Empty, "Algebra", count, title),
            CombineKey: key);

    private static NotificationFollowUp FollowUp() =>
        NotificationFollowUp.Of(notification => new FollowUpJob(notification.Id, notification.UserId));

    private sealed record FollowUpJob(Guid NotificationId, Guid UserId) : EducationPlatform.Application.Common.Jobs.IJob;
}
