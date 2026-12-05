namespace EducationPlatform.Application.Notifications.Payloads;

/// <summary><c>FaqUpdated</c> and <c>MaterialRejected</c> (data-model.md "Payloads"), raised by 012.</summary>
public sealed record CourseContentPayload(Guid CourseId, string CourseTitle, string ItemTitle)
{
    public const int ItemTitleMaxLength = 200;

    public static CourseContentPayload Create(Guid courseId, string courseTitle, string itemTitle) =>
        new(courseId, courseTitle, NotificationPayloads.CutRequired(itemTitle, ItemTitleMaxLength));
}
