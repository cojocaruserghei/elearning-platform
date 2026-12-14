using System.Text.Json;

namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary>
/// <c>QuestionAnswered</c> (029 data-model.md "Notifications"). Combined per question within 5 minutes: the
/// counts add up. Never what was written (FR-019).
/// </summary>
public sealed record QuestionAnsweredPayload(
    Guid CourseId,
    string CourseTitle,
    Guid QuestionId,
    int Count) : ICombinablePayload
{
    public static QuestionAnsweredPayload Create(Guid courseId, string courseTitle, Guid questionId) =>
        new(courseId, courseTitle, questionId, 1);

    public object CombineWith(JsonElement existing) =>
        this with { Count = NotificationPayloads.PreviousCount(existing) + Count };
}
