namespace EducationPlatform.Application.Common.Email.UseCases.Commands.QueueTestEmail;

public sealed record QueueTestEmailResult(Guid? EmailId, QueueTestEmailError? Error)
{
    public bool Succeeded => Error is null;

    public static QueueTestEmailResult Success(Guid emailId) => new(emailId, null);

    public static QueueTestEmailResult Failure(QueueTestEmailError error) => new(null, error);
}
