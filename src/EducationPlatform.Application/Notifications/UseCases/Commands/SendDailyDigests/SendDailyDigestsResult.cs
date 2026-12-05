namespace EducationPlatform.Application.Notifications.UseCases.Commands.SendDailyDigests;

/// <summary>
/// What a run did: the UTC <paramref name="Date"/> it covered, the digests it added, and the users it
/// skipped because their digest already existed.
/// </summary>
public sealed record SendDailyDigestsResult(DateOnly Date, int Created, int Skipped);
