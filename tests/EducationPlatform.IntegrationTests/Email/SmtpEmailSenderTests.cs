using EducationPlatform.Infrastructure.Email;
using Microsoft.Extensions.Options;

namespace EducationPlatform.IntegrationTests.Email;

/// <summary>A real send to a Mailpit container (research R12).</summary>
public sealed class SmtpEmailSenderTests(MailpitFixture mailpit) : IClassFixture<MailpitFixture>
{
    [Fact]
    public async Task SendAsync_DeliversBothPartsAndTheUnsubscribeHeaders()
    {
        var sender = new SmtpEmailSender(Options.Create(new EmailSettings
        {
            Smtp = new SmtpSettings { Host = mailpit.Host, Port = mailpit.SmtpPort, Security = SmtpSecurity.None },
            From = new FromSettings { Address = "no-reply@education-platform.test", Name = "Education Platform" },
            PublicBaseUrl = "http://localhost:5173"
        }));

        var withUnsubscribe = Envelope("with-unsubscribe@example.com", "Subject A", "https://app.example.com/u?t=1");
        var without = Envelope("without@example.com", "Subject B", null);

        var results = await sender.SendAsync([withUnsubscribe, without], CancellationToken.None);

        Assert.All(results, result => Assert.Equal(EmailSendOutcome.Sent, result.Outcome));

        var messages = await mailpit.ListMessagesAsync();
        var first = messages.Single(m => m.To.Any(to => to.Address == "with-unsubscribe@example.com"));
        var second = messages.Single(m => m.To.Any(to => to.Address == "without@example.com"));

        var message = await mailpit.GetMessageAsync(first.Id);
        Assert.NotNull(message);
        Assert.Equal("Subject A", message.Subject);
        Assert.Equal("no-reply@education-platform.test", message.From.Address);
        Assert.Contains("<p>Hello &amp; welcome</p>", message.Html);
        Assert.Contains("Hello & welcome", message.Text);

        var headers = await mailpit.GetHeadersAsync(first.Id);
        Assert.Equal("<https://app.example.com/u?t=1>", Assert.Single(headers!["List-Unsubscribe"]));
        Assert.Equal("List-Unsubscribe=One-Click", Assert.Single(headers["List-Unsubscribe-Post"]));

        var otherHeaders = await mailpit.GetHeadersAsync(second.Id);
        Assert.False(otherHeaders!.ContainsKey("List-Unsubscribe"));
    }

    [Fact]
    public async Task SendAsync_NoServer_ReportsTheWholeBatchTransient()
    {
        var sender = new SmtpEmailSender(Options.Create(new EmailSettings
        {
            Smtp = new SmtpSettings { Host = "127.0.0.1", Port = 1, Security = SmtpSecurity.None },
            From = new FromSettings { Address = "no-reply@education-platform.test" },
            PublicBaseUrl = "http://localhost:5173"
        }));

        var results = await sender.SendAsync(
            [Envelope("a@example.com", "A", null), Envelope("b@example.com", "B", null)],
            CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.All(results, result =>
        {
            Assert.Equal(EmailSendOutcome.Transient, result.Outcome);
            Assert.DoesNotContain("@example.com", result.Error);
        });
    }

    private static EmailEnvelope Envelope(string to, string subject, string? unsubscribeUrl) =>
        new(Guid.NewGuid(), to, "Test", new RenderedEmail(subject, "<p>Hello &amp; welcome</p>", "Hello & welcome"), unsubscribeUrl);
}
