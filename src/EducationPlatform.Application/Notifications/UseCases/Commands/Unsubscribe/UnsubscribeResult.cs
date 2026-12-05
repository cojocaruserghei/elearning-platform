namespace EducationPlatform.Application.Notifications.UseCases.Commands.Unsubscribe;

public sealed record UnsubscribeResult(UnsubscribeError? Error)
{
    public bool Succeeded => Error is null;

    public static UnsubscribeResult Success() => new((UnsubscribeError?)null);

    public static UnsubscribeResult Failure(UnsubscribeError error) => new(error);
}
