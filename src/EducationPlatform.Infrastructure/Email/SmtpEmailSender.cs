using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// Sends over SMTP with MailKit (spec 009 research R4, R5, R10). A failure to connect or log in
/// counts against the whole batch; after a connection breaks mid-batch, the rest of the batch is
/// reported transient and retried later.
/// </summary>
public sealed class SmtpEmailSender(IOptions<EmailSettings> options) : IEmailSender
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private const string DevelopmentHost = "localhost";
    private const string DevelopmentFromAddress = "no-reply@localhost";

    public async Task<IReadOnlyList<EmailSendResult>> SendAsync(
        IReadOnlyList<EmailEnvelope> envelopes,
        CancellationToken cancellationToken)
    {
        if (envelopes.Count == 0)
        {
            return [];
        }

        var settings = options.Value.Smtp;
        var results = new List<EmailSendResult>(envelopes.Count);

        using var client = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };

        try
        {
            await client.ConnectAsync(
                string.IsNullOrWhiteSpace(settings.Host) ? DevelopmentHost : settings.Host,
                settings.Port,
                ToSocketOptions(settings.Security),
                cancellationToken);

            if (!string.IsNullOrEmpty(settings.UserName))
            {
                await client.AuthenticateAsync(settings.UserName, settings.Password ?? string.Empty, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            var (_, error) = Classify(exception);
            return envelopes
                .Select(envelope => new EmailSendResult(envelope.Id, EmailSendOutcome.Transient, error))
                .ToList();
        }

        foreach (var envelope in envelopes)
        {
            if (!client.IsConnected)
            {
                results.Add(new EmailSendResult(envelope.Id, EmailSendOutcome.Transient, "Connection lost"));
                continue;
            }

            try
            {
                using var message = BuildMessage(envelope);
                await client.SendAsync(message, cancellationToken);
                results.Add(new EmailSendResult(envelope.Id, EmailSendOutcome.Sent, null));
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                var (outcome, error) = Classify(exception);
                results.Add(new EmailSendResult(envelope.Id, outcome, error));
            }
        }

        if (client.IsConnected)
        {
            try
            {
                await client.DisconnectAsync(quit: true, CancellationToken.None);
            }
            catch (Exception exception) when (exception is IOException or SocketException or ProtocolException)
            {
                // Every email already has its outcome.
            }
        }

        return results;
    }

    /// <summary>
    /// Builds the MIME message: HTML and text parts, From from settings, and the one-click unsubscribe
    /// headers when an unsubscribe URL is set (RFC 8058). Display names are kept to one line.
    /// </summary>
    public MimeMessage BuildMessage(EmailEnvelope envelope)
    {
        var from = options.Value.From;
        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            EmailTemplateRenderer.OneLine(from.Name),
            string.IsNullOrWhiteSpace(from.Address) ? DevelopmentFromAddress : from.Address.Trim()));

        message.To.Add(new MailboxAddress(
            envelope.ToName is null ? string.Empty : EmailTemplateRenderer.OneLine(envelope.ToName),
            envelope.ToAddress));

        message.Subject = EmailTemplateRenderer.OneLine(envelope.Content.Subject);

        if (envelope.UnsubscribeUrl is not null)
        {
            message.Headers.Add(HeaderId.ListUnsubscribe, $"<{envelope.UnsubscribeUrl}>");
            message.Headers.Add("List-Unsubscribe-Post", "List-Unsubscribe=One-Click");
        }

        message.Body = new BodyBuilder
        {
            HtmlBody = envelope.Content.Html,
            TextBody = envelope.Content.Text
        }.ToMessageBody();

        return message;
    }

    /// <summary>
    /// A 5xx reply or an unusable message is permanent; everything else (4xx, protocol, network,
    /// authentication, timeouts) is transient (research R4).
    /// </summary>
    public static (EmailSendOutcome Outcome, string Error) Classify(Exception exception) =>
        exception switch
        {
            SmtpCommandException command => (
                (int)command.StatusCode >= 500 ? EmailSendOutcome.Permanent : EmailSendOutcome.Transient,
                $"{nameof(SmtpCommandException)} {(int)command.StatusCode} {command.ErrorCode}"),
            ParseException or FormatException or ArgumentException => (
                EmailSendOutcome.Permanent,
                exception.GetType().Name),
            SocketException socket => (
                EmailSendOutcome.Transient,
                $"{nameof(SocketException)} {socket.SocketErrorCode}"),
            _ => (EmailSendOutcome.Transient, exception.GetType().Name)
        };

    private static SecureSocketOptions ToSocketOptions(SmtpSecurity security) =>
        security switch
        {
            SmtpSecurity.None => SecureSocketOptions.None,
            SmtpSecurity.StartTls => SecureSocketOptions.StartTls,
            SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
            _ => SecureSocketOptions.Auto
        };
}
