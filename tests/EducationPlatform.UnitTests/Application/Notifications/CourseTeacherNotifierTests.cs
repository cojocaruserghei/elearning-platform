using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Emails;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Application.Notifications.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>027 research R5.</summary>
public sealed class CourseTeacherNotifierTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    private readonly Guid previousTeacherId = Guid.NewGuid();
    private readonly Guid newTeacherId = Guid.NewGuid();
    private readonly Course course;
    private readonly Mock<INotificationPublisher> publisher = new();
    private readonly List<NotificationRequest> requests = [];

    public CourseTeacherNotifierTests()
    {
        course = Course.Create("Algebra", null, previousTeacherId, Now.AddDays(-10));
        course.ReassignTeacher(newTeacherId, Now);

        publisher
            .Setup(x => x.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) => requests.Add(request))
            .Returns(Task.CompletedTask);
    }

    [Fact]
    public async Task TeacherChanged_NotifiesTheNewTeacherThatTheCourseIsTheirs()
    {
        await new CourseTeacherNotifier(publisher.Object).TeacherChangedAsync(course, previousTeacherId, CancellationToken.None);

        var request = Assert.Single(requests, r => r.Type == NotificationType.CourseAssigned);
        Assert.Equal([newTeacherId], request.RecipientIds);
        Assert.Equal(new CourseTeacherChangedPayload(course.Id, "Algebra"), request.Payload);
        Assert.Null(request.CombineKey);

        var email = request.Email!(Recipient(newTeacherId));
        Assert.Equal(CourseAssignedEmail.TemplateName, email.TemplateName);
        Assert.Equal(new CourseAssignedEmail("Ana", course.Id, "Algebra"), email.Message);
    }

    [Fact]
    public async Task TeacherChanged_NotifiesTheFormerTeacherThatTheCourseMoved()
    {
        await new CourseTeacherNotifier(publisher.Object).TeacherChangedAsync(course, previousTeacherId, CancellationToken.None);

        var request = Assert.Single(requests, r => r.Type == NotificationType.CourseUnassigned);
        Assert.Equal([previousTeacherId], request.RecipientIds);
        Assert.Equal(new CourseTeacherChangedPayload(course.Id, "Algebra"), request.Payload);

        var email = request.Email!(Recipient(previousTeacherId));
        Assert.Equal(CourseUnassignedEmail.TemplateName, email.TemplateName);
        Assert.Equal(new CourseUnassignedEmail("Ana", course.Id, "Algebra"), email.Message);
    }

    [Fact]
    public async Task TeacherChanged_PublishesExactlyTwoRequests()
    {
        await new CourseTeacherNotifier(publisher.Object).TeacherChangedAsync(course, previousTeacherId, CancellationToken.None);

        Assert.Equal(2, requests.Count);
    }

    private static Recipient Recipient(Guid userId) => new(userId, "ana@example.test", "Ana", "en", true);
}
