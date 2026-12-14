using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Jobs.SendQuestionAnsweredEmail;
using EducationPlatform.Application.Notifications.Jobs.SendStudentQuestionEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>029 FR-026, FR-027, FR-029, contracts/notifications.md "When".</summary>
public sealed class QuestionNotifierTests
{
    private const string Secret = "MARKER what the student wrote";

    private static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Guid studentId = Guid.NewGuid();
    private readonly Course course;
    private readonly CourseQuestion question;
    private readonly Mock<INotificationPublisher> publisher = new();
    private readonly List<NotificationRequest> requests = [];

    public QuestionNotifierTests()
    {
        course = Course.Create("Algebra", null, teacherId, Now.AddDays(-10));
        question = CourseQuestion.Ask(course.Id, studentId, Secret, null, Now).Question;
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) => requests.Add(request))
            .Returns(Task.CompletedTask);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StudentWrote_GoesOnlyToTheCoursesCurrentTeacher(bool isFollowUp)
    {
        var newTeacher = Guid.NewGuid();
        course.ReassignTeacher(newTeacher, Now);

        await Notifier().StudentWroteAsync(course, question, "Ana", isFollowUp, CancellationToken.None);

        // Roles play no part: an Admin who teaches the course is its teacher, and no other Admin is told.
        var request = Assert.Single(requests);
        Assert.Equal(NotificationType.StudentQuestion, request.Type);
        Assert.Equal([newTeacher], request.RecipientIds);
        Assert.Equal(
            StudentQuestionPayload.Create(course.Id, "Algebra", "Ana", isFollowUp, question.Id),
            request.Payload);
        Assert.Equal($"student-question:{course.Id}", request.CombineKey);
    }

    [Fact]
    public async Task TeacherReplied_GoesOnlyToTheStudentWhoAsked()
    {
        await Notifier().TeacherRepliedAsync(course, question, CancellationToken.None);

        var request = Assert.Single(requests);
        Assert.Equal(NotificationType.QuestionAnswered, request.Type);
        Assert.Equal([studentId], request.RecipientIds);
        Assert.Equal(QuestionAnsweredPayload.Create(course.Id, "Algebra", question.Id), request.Payload);
        Assert.Equal($"question-answered:{question.Id}", request.CombineKey);
    }

    [Fact]
    public async Task Both_EmailOnlyWhenTheWindowCloses_AndCarryNoText()
    {
        await Notifier().StudentWroteAsync(course, question, "Ana", false, CancellationToken.None);
        await Notifier().TeacherRepliedAsync(course, question, CancellationToken.None);

        Assert.All(requests, request =>
        {
            Assert.Null(request.Email);
            Assert.DoesNotContain("MARKER", NotificationPayloads.Serialize(request.Payload));
        });
        Assert.Equal(
            new object[]
            {
                new SendStudentQuestionEmailJob(Guid.Empty, teacherId),
                new SendQuestionAnsweredEmailJob(Guid.Empty, studentId)
            },
            requests.Select(FollowUp));
    }

    /// <summary>The job for the end of the window, without its notification's ID.</summary>
    private static object FollowUp(NotificationRequest request)
    {
        var notification = Notification.Create(
            request.RecipientIds.Single(), request.Type, "{}", Now, request.CombineKey);
        var jobs = new RecordingJobScheduler();
        request.AfterCombineWindow!.ScheduleOn(jobs, notification, Now.AddMinutes(5));

        var (job, at) = Assert.Single(jobs.Scheduled);
        Assert.Equal(Now.AddMinutes(5), at);
        return job switch
        {
            SendStudentQuestionEmailJob email when email.NotificationId == notification.Id =>
                email with { NotificationId = Guid.Empty },
            SendQuestionAnsweredEmailJob email when email.NotificationId == notification.Id =>
                email with { NotificationId = Guid.Empty },
            _ => job
        };
    }

    private QuestionNotifier Notifier() => new(publisher.Object);
}
