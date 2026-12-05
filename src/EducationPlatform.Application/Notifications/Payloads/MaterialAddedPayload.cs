using System.Text.Json;

namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// <c>MaterialAdded</c> (data-model.md "Payloads"), raised by 012. Combined per course within 5 minutes:
/// the counts add up and the latest title wins (research R7).
/// </summary>
public sealed record MaterialAddedPayload(Guid CourseId, string CourseTitle, int Count, string LatestTitle)
    : ICombinablePayload
{
    public const int LatestTitleMaxLength = 200;

    public static MaterialAddedPayload Create(Guid courseId, string courseTitle, int count, string latestTitle) =>
        new(courseId, courseTitle, count, NotificationPayloads.CutRequired(latestTitle, LatestTitleMaxLength));

    public object CombineWith(JsonElement existing)
    {
        var previous = existing.TryGetProperty("count", out var value) && value.TryGetInt32(out var count)
            ? count
            : 0;

        return this with { Count = previous + Count };
    }
}
