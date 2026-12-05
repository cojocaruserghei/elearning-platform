using EducationPlatform.Infrastructure.Email;
using EducationPlatform.UnitTests.Infrastructure.Jobs;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Email;

public sealed class EmailProcessorTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private const string Address = "secret.person@example.com";

    private readonly FakeOutgoingEmailStore store = new();
    private readonly FakeEmailSender sender = new();
    private readonly FakeEmailRenderer renderer = new();
    private readonly EmailTestClock clock = new(Start);
    private readonly RecordingLogger<EmailProcessor> logger = new();
    private readonly EmailSettings settings = new() { PublicBaseUrl = "http://localhost:5173" };

    [Fact]
    public async Task ProcessDue_Accepted_IsSentAndModelCleared()
    {
        var email = Add();

        var result = await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(1, result.Claimed);
        Assert.Equal(OutgoingEmailStatus.Sent, email.Status);
        Assert.Equal(1, email.Attempts);
        Assert.Equal(Start, email.SentAt);
        Assert.Null(email.ModelJson);
        Assert.Equal(Address, Assert.Single(sender.Sent).ToAddress);
    }

    [Fact]
    public async Task ProcessDue_PermanentRejection_FailsAtOnce()
    {
        var email = Add();
        sender.Respond = e => new EmailSendResult(e.Id, EmailSendOutcome.Permanent, "SmtpCommandException 550 RecipientNotAccepted");

        await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(OutgoingEmailStatus.Failed, email.Status);
        Assert.Equal(1, email.Attempts);
        Assert.Null(email.ModelJson);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Error);
    }

    [Fact]
    public async Task ProcessDue_RenderError_FailsAtOnceWithoutSending()
    {
        var email = Add(template: "Broken");
        renderer.Broken.Add("Broken");

        await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(OutgoingEmailStatus.Failed, email.Status);
        Assert.StartsWith(nameof(EmailRenderException), email.LastError);
        Assert.Empty(sender.Sent);
    }

    [Fact]
    public async Task ProcessDue_TransientFailures_FollowTheRetryScheduleThenFail()
    {
        var email = Add();
        sender.Respond = e => new EmailSendResult(e.Id, EmailSendOutcome.Transient, "IOException");
        var expectedDelays = new[] { 1, 5, 15, 60 };

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await Processor().ProcessDueAsync(CancellationToken.None);

            Assert.Equal(OutgoingEmailStatus.Pending, email.Status);
            Assert.Equal(attempt, email.Attempts);
            Assert.Equal(clock.Now.AddMinutes(expectedDelays[attempt - 1]), email.NextAttemptAt);
            Assert.NotNull(email.ModelJson);

            clock.Now = email.NextAttemptAt;
        }

        await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(OutgoingEmailStatus.Failed, email.Status);
        Assert.Equal(5, email.Attempts);
        Assert.Equal(5, sender.Sent.Count);
        Assert.Null(email.ModelJson);
    }

    [Fact]
    public async Task ProcessDue_RetryNotYetDue_IsNotClaimed()
    {
        var email = Add();
        sender.Respond = e => new EmailSendResult(e.Id, EmailSendOutcome.Transient, "IOException");
        await Processor().ProcessDueAsync(CancellationToken.None);

        clock.Now = Start.AddSeconds(59);
        var result = await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(0, result.Claimed);
        Assert.Single(sender.Sent);
        Assert.Equal(1, email.Attempts);
    }

    [Fact]
    public async Task ProcessDue_ConnectionFailure_CountsAgainstTheWholeBatch()
    {
        var emails = Enumerable.Range(0, 3).Select(_ => Add()).ToList();
        sender.Respond = e => new EmailSendResult(e.Id, EmailSendOutcome.Transient, "SocketException ConnectionRefused");

        await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.All(emails, email =>
        {
            Assert.Equal(OutgoingEmailStatus.Pending, email.Status);
            Assert.Equal(1, email.Attempts);
            Assert.Equal("SocketException ConnectionRefused", email.LastError);
        });
    }

    [Fact]
    public async Task ProcessDue_Errors_NeverHoldTheAddress()
    {
        var email = Add();
        sender.Respond = e => new EmailSendResult(e.Id, EmailSendOutcome.Permanent, "SmtpCommandException 550 MailboxUnavailable");

        await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.DoesNotContain(Address, email.LastError);
        Assert.All(logger.Entries, entry =>
        {
            Assert.DoesNotContain(Address, entry.Message);
            Assert.DoesNotContain("secret", entry.Message);
        });
    }

    [Fact]
    public async Task ProcessDue_PerMinuteCap_LimitsTheClaim()
    {
        settings.Sending.MaxPerMinute = 10;
        store.ExtraRecentAttempts = 7;
        for (var i = 0; i < 5; i++)
        {
            Add();
        }

        var result = await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(3, store.LastClaimLimit);
        Assert.Equal(3, result.Claimed);
        Assert.True(result.CapReached);
        Assert.Equal(3, sender.Sent.Count);
    }

    [Fact]
    public async Task ProcessDue_CapAlreadyReached_ClaimsNothing()
    {
        settings.Sending.MaxPerMinute = 10;
        store.ExtraRecentAttempts = 10;
        Add();

        var result = await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(0, result.Claimed);
        Assert.True(result.CapReached);
        Assert.Null(store.LastClaimLimit);
    }

    [Fact]
    public async Task ProcessDue_BatchSize_LimitsTheClaim()
    {
        settings.Sending.BatchSize = 2;
        for (var i = 0; i < 5; i++)
        {
            Add();
        }

        var result = await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(2, result.Claimed);
        Assert.False(result.CapReached);
    }

    [Fact]
    public async Task ProcessDue_RendersInTheRowsStoredLanguage()
    {
        Add(language: "ru");
        Add(language: "ro");

        await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal(["ru", "ro"], renderer.Calls.Select(call => call.Language));
        Assert.Contains(sender.Sent, envelope => envelope.Content.Subject == "TestEmail|ru");
    }

    [Fact]
    public async Task ProcessDue_PageUrl_GoesToTheFooterAndTheHeaderKeepsTheOneClickUrl()
    {
        var email = OutgoingEmail.Create(
            "TestEmail", Address, null, "en", """{"recipientName":"Secret"}""",
            "https://api.example.com/api/notifications/unsubscribe?token=t", clock.Now,
            "https://app.example.com/unsubscribe?token=t");
        store.Rows.Add(email);

        await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal("https://app.example.com/unsubscribe?token=t", Assert.Single(renderer.UnsubscribeUrls));
        Assert.Equal(
            "https://api.example.com/api/notifications/unsubscribe?token=t",
            Assert.Single(sender.Sent).UnsubscribeUrl);
    }

    [Fact]
    public async Task ProcessDue_NoPageUrl_FooterFallsBackToTheUnsubscribeUrl()
    {
        var email = OutgoingEmail.Create(
            "TestEmail", Address, null, "en", """{"recipientName":"Secret"}""",
            "https://app.example.com/u?token=t", clock.Now);
        store.Rows.Add(email);

        await Processor().ProcessDueAsync(CancellationToken.None);

        Assert.Equal("https://app.example.com/u?token=t", Assert.Single(renderer.UnsubscribeUrls));
        Assert.Equal("https://app.example.com/u?token=t", Assert.Single(sender.Sent).UnsubscribeUrl);
    }

    private OutgoingEmail Add(string template = "TestEmail", string language = "en")
    {
        var email = OutgoingEmail.Create(template, Address, "Secret Person", language, """{"recipientName":"Secret"}""", null, clock.Now);
        store.Rows.Add(email);
        return email;
    }

    private EmailProcessor Processor() =>
        new(store, renderer, sender, clock, Options.Create(settings), logger);
}
