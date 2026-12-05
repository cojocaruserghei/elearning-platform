using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.Application.Notifications;

/// <summary>
/// An email to queue with a notification. It keeps the message's type, which
/// <see cref="IEmailOutbox.Enqueue{TMessage}"/> needs for the template name.
/// </summary>
public abstract class NotificationEmail
{
    private NotificationEmail()
    {
    }

    public static NotificationEmail Of<TMessage>(TMessage message)
        where TMessage : IEmailMessage =>
        new Typed<TMessage>(message);

    public abstract string TemplateName { get; }

    public abstract object Message { get; }

    public abstract Guid EnqueueTo(IEmailOutbox outbox, EmailRecipient to, EmailOptions options);

    private sealed class Typed<TMessage>(TMessage message) : NotificationEmail
        where TMessage : IEmailMessage
    {
        public override string TemplateName => TMessage.TemplateName;

        public override object Message => message;

        public override Guid EnqueueTo(IEmailOutbox outbox, EmailRecipient to, EmailOptions options) =>
            outbox.Enqueue(message, to, options);
    }
}
