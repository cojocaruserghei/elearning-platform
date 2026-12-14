using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Jobs.SendQuestionAnsweredEmail;
using EducationPlatform.Application.Notifications.Jobs.SendStudentQuestionEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Services;

/// <summary>
/// 029 contracts/notifications.md: combinable notifications, emailed once their 5-minute window closes, as for
/// enrollments (025 research R5). The publisher skips a deactivated recipient.
/// </summary>
public sealed class QuestionNotifier(INotificationPublisher publisher) : IQuestionNotifier
{
    public static string StudentQuestionCombineKey(Guid courseId) => $"student-question:{courseId:D}";

    public static string QuestionAnsweredCombineKey(Guid questionId) => $"question-answered:{questionId:D}";

    public Task StudentWroteAsync(
        Course course,
        CourseQuestion question,
        string? studentName,
        bool isFollowUp,
        CancellationToken cancellationToken) =>
        publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.StudentQuestion,
                [course.TeacherId],
                StudentQuestionPayload.Create(course.Id, course.Title, studentName, isFollowUp, question.Id),
                Email: null,
                CombineKey: StudentQuestionCombineKey(course.Id),
                AfterCombineWindow: NotificationFollowUp.Of(
                    notification => new SendStudentQuestionEmailJob(notification.Id, notification.UserId))),
            cancellationToken);

    public Task TeacherRepliedAsync(Course course, CourseQuestion question, CancellationToken cancellationToken) =>
        publisher.PublishAsync(
            new NotificationRequest(
                NotificationType.QuestionAnswered,
                [question.StudentId],
                QuestionAnsweredPayload.Create(course.Id, course.Title, question.Id),
                Email: null,
                CombineKey: QuestionAnsweredCombineKey(question.Id),
                AfterCombineWindow: NotificationFollowUp.Of(
                    notification => new SendQuestionAnsweredEmailJob(notification.Id, notification.UserId))),
            cancellationToken);
}
