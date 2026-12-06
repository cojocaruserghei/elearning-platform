using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Jobs.SendMaterialAddedEmail;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>Spec 012 FR-008, research R7.</summary>
public sealed class CourseContentNotifierTests
{
    private static readonly DateTimeOffset Now = ContentTestKit.Now;

    private readonly Course course = Course.Create("Chemistry", null, Guid.NewGuid(), Now.AddDays(-10));
    private readonly Mock<IEnrollmentRepository> enrollments = new();
    private readonly Mock<INotificationPublisher> publisher = new();
    private readonly List<NotificationRequest> requests = [];
    private readonly Recipient ana = new(Guid.NewGuid(), "ana@example.com", "Ana", "ro", true);

    public CourseContentNotifierTests()
    {
        publisher
            .Setup(x => x.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) => requests.Add(request))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task MaterialAdded_GoesToActiveStudents_Combined_WithTheEmailAfterTheWindow()
    {
        var students = Students(2);
        var material = ContentTestKit.Material(course.Id, ScanStatus.Clean, title: "Week 1");

        await Notifier().MaterialAddedAsync(course, material, CancellationToken.None);

        var request = Assert.Single(requests);
        Assert.Equal(NotificationType.MaterialAdded, request.Type);
        Assert.Equal(students, request.RecipientIds);
        Assert.Equal(MaterialAddedPayload.Create(course.Id, "Chemistry", 1, "Week 1"), request.Payload);
        Assert.Equal($"material-added:{course.Id}", request.CombineKey);
        Assert.Null(request.Email);

        var notification = Notification.Create(ana.UserId, NotificationType.MaterialAdded, "{}", Now, request.CombineKey);
        var jobs = new RecordingJobScheduler();
        request.AfterCombineWindow!.ScheduleOn(jobs, notification, Now.AddMinutes(5));
        Assert.Equal((new SendMaterialAddedEmailJob(notification.Id, ana.UserId), Now.AddMinutes(5)), Assert.Single(jobs.Scheduled));
    }

    [Fact]
    public async Task MaterialAdded_WithoutATitle_UsesTheFileName()
    {
        Students(1);

        await Notifier().MaterialAddedAsync(course, ContentTestKit.Material(course.Id, title: null), CancellationToken.None);

        Assert.Equal("week1.pdf", ((MaterialAddedPayload)Assert.Single(requests).Payload).LatestTitle);
    }

    [Fact]
    public async Task MaterialAdded_NoStudents_PublishesNothing()
    {
        Students(0);

        await Notifier().MaterialAddedAsync(course, ContentTestKit.Material(course.Id), CancellationToken.None);

        Assert.Empty(requests);
    }

    [Fact]
    public async Task MaterialRejected_GoesToTheUploaderOnly_WithAnEmail()
    {
        var uploader = Guid.NewGuid();
        var material = ContentTestKit.Material(course.Id, ScanStatus.Infected, uploadedBy: uploader);

        await Notifier().MaterialRejectedAsync(course, material, CancellationToken.None);

        var request = Assert.Single(requests);
        Assert.Equal(NotificationType.MaterialRejected, request.Type);
        Assert.Equal([uploader], request.RecipientIds);
        Assert.Equal(CourseContentPayload.Create(course.Id, "Chemistry", "week1.pdf"), request.Payload);
        Assert.Null(request.CombineKey);
        Assert.Equal(
            new MaterialRejectedEmail("Ana", course.Id, "Chemistry", "week1.pdf"),
            request.Email!(ana).Message);
        enrollments.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FaqUpdated_GoesToActiveStudents_WithTheQuestion()
    {
        var students = Students(1);
        var item = CourseFaqItem.Create(Guid.NewGuid(), course.Id, "When is the exam?", "In June.", 0, Now);

        await Notifier().FaqUpdatedAsync(course, item, CancellationToken.None);

        var request = Assert.Single(requests);
        Assert.Equal(NotificationType.FaqUpdated, request.Type);
        Assert.Equal(students, request.RecipientIds);
        Assert.Equal(CourseContentPayload.Create(course.Id, "Chemistry", "When is the exam?"), request.Payload);
        Assert.Equal(new FaqUpdatedEmail("Ana", course.Id, "Chemistry", "When is the exam?"), request.Email!(ana).Message);
    }

    private List<Guid> Students(int count)
    {
        var ids = Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToList();
        enrollments.Setup(x => x.GetActiveStudentIdsAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ids);
        return ids;
    }

    private CourseContentNotifier Notifier() => new(enrollments.Object, publisher.Object);
}
