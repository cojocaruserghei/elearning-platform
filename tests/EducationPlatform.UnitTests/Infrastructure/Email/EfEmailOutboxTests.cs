using System.Text.Json;
using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace EducationPlatform.UnitTests.Infrastructure.Email;

public sealed class EfEmailOutboxTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    // Adding an entity never opens a connection, so no database is needed.
    private readonly EducationPlatformDbContext context = new(
        new DbContextOptionsBuilder<EducationPlatformDbContext>()
            .UseNpgsql("Host=localhost;Database=unused")
            .Options);

    private readonly Mock<IJobScheduler> scheduler = new();

    public void Dispose() => context.Dispose();

    [Fact]
    public void Enqueue_Message_AddsOnePendingRowWithCamelCaseModel()
    {
        var id = Outbox().Enqueue(
            new SampleEmail("Ana", 3),
            new EmailRecipient(" ana@example.com ", "Ana\r\nPopescu"),
            new EmailOptions("ro-MD"));

        var email = Assert.Single(Added());
        Assert.Equal(id, email.Id);
        Assert.Equal(SampleEmail.TemplateName, email.Template);
        Assert.Equal("ana@example.com", email.ToAddress);
        Assert.Equal("Ana Popescu", email.ToName);
        Assert.Equal("ro", email.Language);
        Assert.Equal(OutgoingEmailStatus.Pending, email.Status);
        Assert.Equal(Now, email.NextAttemptAt);

        using var model = JsonDocument.Parse(email.ModelJson!);
        Assert.Equal("Ana", model.RootElement.GetProperty("recipientName").GetString());
        Assert.Equal(3, model.RootElement.GetProperty("lessonCount").GetInt32());
    }

    [Theory]
    [InlineData(null, "en")]
    [InlineData("de", "en")]
    [InlineData("RU", "ru")]
    public void Enqueue_Language_IsNormalized(string? language, string expected)
    {
        Outbox().Enqueue(new SampleEmail("Ana", 1), new EmailRecipient("a@example.com"), new EmailOptions(language));

        Assert.Equal(expected, Assert.Single(Added()).Language);
    }

    [Fact]
    public void Enqueue_UnsubscribeUrl_IsStored()
    {
        Outbox().Enqueue(
            new SampleEmail("Ana", 1),
            new EmailRecipient("a@example.com"),
            new EmailOptions(UnsubscribeUrl: new Uri("https://app.example.com/unsubscribe?token=abc")));

        Assert.Equal("https://app.example.com/unsubscribe?token=abc", Assert.Single(Added()).UnsubscribeUrl);
    }

    [Fact]
    public void Enqueue_UnsubscribePageUrl_IsStoredNextToTheUnsubscribeUrl()
    {
        Outbox().Enqueue(
            new SampleEmail("Ana", 1),
            new EmailRecipient("a@example.com"),
            new EmailOptions(
                UnsubscribeUrl: new Uri("https://api.example.com/api/notifications/unsubscribe?token=abc"),
                UnsubscribePageUrl: new Uri("https://app.example.com/unsubscribe?token=abc")));

        var email = Assert.Single(Added());
        Assert.Equal("https://api.example.com/api/notifications/unsubscribe?token=abc", email.UnsubscribeUrl);
        Assert.Equal("https://app.example.com/unsubscribe?token=abc", email.UnsubscribePageUrl);
        Assert.Equal("https://app.example.com/unsubscribe?token=abc", email.FooterUnsubscribeUrl);
    }

    [Fact]
    public void Enqueue_UnsubscribePageUrlWithoutUnsubscribeUrl_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => Outbox().Enqueue(
                new SampleEmail("Ana", 1),
                new EmailRecipient("a@example.com"),
                new EmailOptions(UnsubscribePageUrl: new Uri("https://app.example.com/unsubscribe?token=abc"))));
    }

    [Fact]
    public void Enqueue_RelativeUnsubscribePageUrl_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => Outbox().Enqueue(
                new SampleEmail("Ana", 1),
                new EmailRecipient("a@example.com"),
                new EmailOptions(
                    UnsubscribeUrl: new Uri("https://api.example.com/u"),
                    UnsubscribePageUrl: new Uri("/unsubscribe", UriKind.Relative))));
    }

    [Fact]
    public void Enqueue_ManyEmails_QueuesOneSendJob()
    {
        var outbox = Outbox();

        outbox.Enqueue(new SampleEmail("A", 1), new EmailRecipient("a@example.com"));
        outbox.Enqueue(new SampleEmail("B", 1), new EmailRecipient("b@example.com"));
        outbox.Enqueue(new SampleEmail("C", 1), new EmailRecipient("c@example.com"));

        Assert.Equal(3, Added().Count);
        scheduler.Verify(s => s.Enqueue(It.IsAny<SendDueEmailsJob>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-address")]
    [InlineData("Ana <ana@example.com>")]
    [InlineData("a@example.com\r\nBcc: b@example.com")]
    public void Enqueue_BadAddress_ThrowsAndAddsNothing(string address)
    {
        Assert.Throws<ArgumentException>(() =>
            Outbox().Enqueue(new SampleEmail("Ana", 1), new EmailRecipient(address)));

        Assert.Empty(Added());
        scheduler.Verify(s => s.Enqueue(It.IsAny<SendDueEmailsJob>()), Times.Never);
    }

    [Fact]
    public void Enqueue_RelativeUnsubscribeUrl_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Outbox().Enqueue(
                new SampleEmail("Ana", 1),
                new EmailRecipient("a@example.com"),
                new EmailOptions(UnsubscribeUrl: new Uri("/u", UriKind.Relative))));
    }

    private EfEmailOutbox Outbox() => new(context, scheduler.Object, new EmailTestClock(Now));

    private List<OutgoingEmail> Added() =>
        context.ChangeTracker.Entries<OutgoingEmail>().Select(entry => entry.Entity).ToList();

    private sealed record SampleEmail(string RecipientName, int LessonCount) : IEmailMessage
    {
        public static string TemplateName => "Sample";
    }
}
