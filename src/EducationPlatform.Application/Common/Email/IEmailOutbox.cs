namespace EducationPlatform.Application.Common.Email;

/// <summary>
/// Queues emails in the current unit of work (spec 009 FR-002). Call it before
/// <c>IUnitOfWork.SaveChangesAsync</c> in the same handler: nothing is stored or sent unless that
/// save succeeds. A background job then sends each email at most once, with retries.
/// </summary>
public interface IEmailOutbox
{
    /// <summary>Queues one email and returns its ID.</summary>
    /// <exception cref="ArgumentException">The recipient's address is blank or malformed.</exception>
    Guid Enqueue<TMessage>(TMessage message, EmailRecipient to, EmailOptions? options = null)
        where TMessage : IEmailMessage;
}
