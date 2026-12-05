using EducationPlatform.Application.Common.Email.Messages;
using EducationPlatform.Application.Common.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Common.Email.UseCases.Commands.QueueTestEmail;

/// <summary>
/// Development only (spec 009 research R11): an admin queues the test email to any address, to check
/// the whole path from the outbox to the mail server.
/// </summary>
public sealed class QueueTestEmailCommandHandler(
    ICurrentUser currentUser,
    IEmailOutbox emailOutbox,
    IUnitOfWork unitOfWork)
    : IRequestHandler<QueueTestEmailCommand, QueueTestEmailResult>
{
    public async Task<QueueTestEmailResult> Handle(
        QueueTestEmailCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || !currentUser.IsInRole("Admin"))
        {
            return QueueTestEmailResult.Failure(QueueTestEmailError.Forbidden);
        }

        var to = request.To.Trim();

        var emailId = emailOutbox.Enqueue(
            new TestEmail(to),
            new EmailRecipient(to),
            new EmailOptions(request.Language));

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return QueueTestEmailResult.Success(emailId);
    }
}
