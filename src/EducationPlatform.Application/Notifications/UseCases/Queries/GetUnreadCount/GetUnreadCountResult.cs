namespace EducationPlatform.Application.Notifications.UseCases.Queries.GetUnreadCount;

public sealed record GetUnreadCountResult(int? Count, GetUnreadCountError? Error)
{
    public bool Succeeded => Count is not null;

    public static GetUnreadCountResult Success(int count) => new(count, null);

    public static GetUnreadCountResult Failure(GetUnreadCountError error) => new(null, error);
}
