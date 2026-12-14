using System.Text.Json;
using EducationPlatform.Application.Identity;

namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// <c>StudentQuestion</c> (029 data-model.md "Notifications"). Combined per course within 5 minutes: the counts
/// add up and the latest message wins. An empty name means the student has none; the client then shows
/// "A student". Never an email address, a user name or what was written (FR-019).
/// </summary>
public sealed record StudentQuestionPayload(
    Guid CourseId,
    string CourseTitle,
    int Count,
    string LatestStudentName,
    bool LatestIsFollowUp,
    Guid LatestQuestionId) : ICombinablePayload
{
    public static StudentQuestionPayload Create(
        Guid courseId,
        string courseTitle,
        string? latestStudentName,
        bool latestIsFollowUp,
        Guid latestQuestionId) =>
        new(
            courseId,
            courseTitle,
            1,
            NotificationPayloads.Cut(latestStudentName, IdentityRules.MaxDisplayNameLength) ?? string.Empty,
            latestIsFollowUp,
            latestQuestionId);

    public object CombineWith(JsonElement existing) =>
        this with { Count = NotificationPayloads.PreviousCount(existing) + Count };
}
