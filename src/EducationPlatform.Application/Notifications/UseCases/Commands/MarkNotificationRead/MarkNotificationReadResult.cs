namespace EducationPlatform.Application.Notifications.UseCases.Commands.MarkNotificationRead;

public sealed record MarkNotificationReadResult(MarkNotificationReadError? Error)
{
    public bool Succeeded => Error is null;

    public static MarkNotificationReadResult Success() => new((MarkNotificationReadError?)null);

    public static MarkNotificationReadResult Failure(MarkNotificationReadError error) => new(error);
}
