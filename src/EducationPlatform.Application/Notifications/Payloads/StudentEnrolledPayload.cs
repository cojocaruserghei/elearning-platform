using System.Text.Json;
using EducationPlatform.Application.Identity;

namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// <c>StudentEnrolled</c> (025 data-model.md "StudentEnrolledPayload"). Combined per course within 5 minutes:
/// the counts add up and the latest student wins (research R4). An empty name means the student has none;
/// the client then shows "A student". Never an email address or user name (FR-002).
/// </summary>
public sealed record StudentEnrolledPayload(
    Guid CourseId,
    string CourseTitle,
    int Count,
    string LatestStudentName,
    bool LatestViaInvitation) : ICombinablePayload
{
    public static StudentEnrolledPayload Create(
        Guid courseId,
        string courseTitle,
        string? latestStudentName,
        bool latestViaInvitation) =>
        new(
            courseId,
            courseTitle,
            1,
            NotificationPayloads.Cut(latestStudentName, IdentityRules.MaxDisplayNameLength) ?? string.Empty,
            latestViaInvitation);

    public object CombineWith(JsonElement existing)
    {
        var previous = existing.ValueKind == JsonValueKind.Object &&
                       existing.TryGetProperty("count", out var value) &&
                       value.ValueKind == JsonValueKind.Number &&
                       value.TryGetInt32(out var count)
            ? Math.Max(count, 0)
            : 0;

        return this with { Count = previous + Count };
    }
}
