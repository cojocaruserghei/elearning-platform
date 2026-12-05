namespace EducationPlatform.Application.Notifications.UseCases.Commands.MarkAllNotificationsRead;

public sealed record MarkAllNotificationsReadResult(int? Marked, MarkAllNotificationsReadError? Error)
{
    public bool Succeeded => Error is null;

    public static MarkAllNotificationsReadResult Success(int marked) => new(marked, null);

    public static MarkAllNotificationsReadResult Failure(MarkAllNotificationsReadError error) => new(null, error);
}
