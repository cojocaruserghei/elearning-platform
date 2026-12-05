using System.Net.Sockets;
using System.Security.Authentication;
using EducationPlatform.Infrastructure.Email;
using MailKit;
using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Options;
using MailKitAuthenticationException = MailKit.Security.AuthenticationException;

namespace EducationPlatform.UnitTests.Infrastructure.Email;

public sealed class SmtpEmailSenderTests
{
    [Theory]
    [InlineData(SmtpStatusCode.MailboxUnavailable)]
    [InlineData(SmtpStatusCode.TransactionFailed)]
    [InlineData(SmtpStatusCode.UserNotLocalTryAlternatePath)]
    public void Classify_5xxReply_IsPermanent(SmtpStatusCode code)
    {
        var (outcome, error) = SmtpEmailSender.Classify(
            new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, code, "user@example.com rejected"));

        Assert.Equal(EmailSendOutcome.Permanent, outcome);
        Assert.Contains(((int)code).ToString(), error);
        Assert.DoesNotContain("user@example.com", error);
    }

    [Theory]
    [InlineData(SmtpStatusCode.MailboxBusy)]
    [InlineData(SmtpStatusCode.InsufficientStorage)]
    [InlineData(SmtpStatusCode.ServiceNotAvailable)]
    public void Classify_4xxReply_IsTransient(SmtpStatusCode code)
    {
        var (outcome, _) = SmtpEmailSender.Classify(
            new SmtpCommandException(SmtpErrorCode.UnexpectedStatusCode, code, "try later"));

        Assert.Equal(EmailSendOutcome.Transient, outcome);
    }

    public static TheoryData<Exception> TransientExceptions => new()
    {
        new SmtpProtocolException("bad reply"),
        new IOException("reset"),
        new SocketException((int)SocketError.ConnectionRefused),
        new MailKitAuthenticationException("bad login"),
        new AuthenticationException("tls"),
        new TimeoutException(),
        new OperationCanceledException(),
        new ServiceNotConnectedException()
    };

    [Theory]
    [MemberData(nameof(TransientExceptions))]
    public void Classify_NetworkProtocolAuthAndTimeout_AreTransient(Exception exception)
    {
        var (outcome, error) = SmtpEmailSender.Classify(exception);

        Assert.Equal(EmailSendOutcome.Transient, outcome);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void BuildMessage_HasBothPartsAndTheConfiguredFrom()
    {
        using var message = Sender().BuildMessage(Envelope(unsubscribeUrl: null));

        var from = Assert.IsType<MailboxAddress>(Assert.Single(message.From));
        Assert.Equal("no-reply@example.com", from.Address);
        Assert.Equal("Education Platform", from.Name);
        Assert.Equal("ana@example.com", Assert.IsType<MailboxAddress>(Assert.Single(message.To)).Address);
        Assert.Equal("Subject line", message.Subject);
        Assert.Equal("<p>Hi</p>", message.HtmlBody);
        Assert.Equal("Hi", message.TextBody);
        Assert.False(message.Headers.Contains(HeaderId.ListUnsubscribe));
        Assert.False(message.Headers.Contains("List-Unsubscribe-Post"));
    }

    [Fact]
    public void BuildMessage_UnsubscribeUrl_AddsBothHeaders()
    {
        using var message = Sender().BuildMessage(Envelope(unsubscribeUrl: "https://app.example.com/u?t=1"));

        Assert.Equal("<https://app.example.com/u?t=1>", message.Headers[HeaderId.ListUnsubscribe]);
        Assert.Equal("List-Unsubscribe=One-Click", message.Headers["List-Unsubscribe-Post"]);
    }

    [Fact]
    public void BuildMessage_LineBreaksInNamesAndSubject_StayOnOneLine()
    {
        var envelope = Envelope(unsubscribeUrl: null) with
        {
            ToName = "Ana\r\nBcc: evil@example.com",
            Content = new RenderedEmail("Hello\r\nBcc: evil@example.com", "<p>Hi</p>", "Hi")
        };

        using var message = Sender(fromName: "Platform\nX-Evil: 1").BuildMessage(envelope);

        Assert.Single(message.To);
        Assert.Empty(message.Bcc);
        Assert.False(message.Headers.Contains("X-Evil"));
        Assert.Equal("Hello Bcc: evil@example.com", message.Subject);
        Assert.Equal("Ana Bcc: evil@example.com", Assert.IsType<MailboxAddress>(message.To[0]).Name);
        Assert.Equal("Platform X-Evil: 1", Assert.IsType<MailboxAddress>(message.From[0]).Name);
    }

    private static SmtpEmailSender Sender(string fromName = "Education Platform") =>
        new(Options.Create(new EmailSettings
        {
            From = new FromSettings { Address = "no-reply@example.com", Name = fromName },
            PublicBaseUrl = "https://app.example.com"
        }));

    private static EmailEnvelope Envelope(string? unsubscribeUrl) =>
        new(Guid.NewGuid(), "ana@example.com", "Ana", new RenderedEmail("Subject line", "<p>Hi</p>", "Hi"), unsubscribeUrl);
}
