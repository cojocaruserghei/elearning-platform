using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.Emails;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;
using INotificationPublisher = EducationPlatform.Application.Notifications.Interfaces.INotificationPublisher;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

public sealed class SendCourseInvitationsCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 15, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset DayStart = new(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);

    private readonly Guid teacherId = Guid.NewGuid();
    private readonly Course course;

    private readonly Mock<ICourseRepository> courses = new();
    private readonly Mock<ICourseSessionRepository> sessions = new();
    private readonly Mock<ICourseInvitationRepository> invitations = new();
    private readonly Mock<IEnrollmentRepository> enrollments = new();
    private readonly Mock<IIdentityService> identity = new();
    private readonly Mock<IRecipientDirectory> directory = new();
    private readonly Mock<IUserProfileRepository> profiles = new();
    private readonly Mock<INotificationPublisher> publisher = new();
    private readonly Mock<IEmailOutbox> outbox = new();
    private readonly Mock<IUnitOfWork> unitOfWork = new();

    private readonly List<AccountMatch> accounts = [];
    private readonly List<CourseInvitation> existing = [];
    private readonly List<Guid> enrolled = [];
    private readonly List<CourseInvitation> added = [];
    private readonly List<NotificationRequest> published = [];
    private readonly List<(CourseInvitationEmail Message, EmailRecipient To, EmailOptions? Options)> emails = [];
    private int createdToday;

    public SendCourseInvitationsCommandHandlerTests()
    {
        course = Course.Create("Algebra", null, teacherId, Now.AddDays(-10));
        course.Publish(Now.AddDays(-9));

        courses.Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
        sessions.Setup(x => x.HasStartedSessionAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        enrollments.Setup(x => x.GetActiveStudentIdsAsync(course.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => enrolled);
        identity.Setup(x => x.FindByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                accounts.Where(account => ids.Contains(account.Id)).ToArray());
        identity.Setup(x => x.FindByEmailsAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<string> addresses, CancellationToken _) =>
                accounts.Where(account => addresses.Contains(account.Email)).ToArray());
        invitations.Setup(x => x.GetForTargetsAsync(
                course.Id, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid _, IReadOnlyCollection<Guid> ids, IReadOnlyCollection<string> addresses, CancellationToken _) =>
                existing.Where(invitation =>
                    (invitation.StudentId is { } id && ids.Contains(id)) ||
                    (invitation.Email is { } email && addresses.Contains(email))).ToArray());
        invitations.Setup(x => x.CountCreatedSinceAsync(course.Id, DayStart, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => createdToday);
        invitations.Setup(x => x.Add(It.IsAny<CourseInvitation>())).Callback<CourseInvitation>(added.Add);
        profiles.Setup(x => x.GetDisplayNameAsync(teacherId, It.IsAny<CancellationToken>())).ReturnsAsync("Ion Teacher");
        directory.Setup(x => x.GetActiveRecipientsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                accounts.Where(account => ids.Contains(account.Id))
                    .Select(account => new Recipient(account.Id, account.Email, account.DisplayName, "ro", EmailNotificationsEnabled: false))
                    .ToArray());
        publisher.Setup(x => x.PublishAsync(It.IsAny<NotificationRequest>(), It.IsAny<CancellationToken>()))
            .Callback<NotificationRequest, CancellationToken>((request, _) => published.Add(request))
            .Returns(Task.CompletedTask);
        outbox.Setup(x => x.Enqueue(It.IsAny<CourseInvitationEmail>(), It.IsAny<EmailRecipient>(), It.IsAny<EmailOptions?>()))
            .Callback<CourseInvitationEmail, EmailRecipient, EmailOptions?>((message, to, options) => emails.Add((message, to, options)))
            .Returns(Guid.NewGuid());
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("Student")]
    public async Task Handle_NotATeacher_IsForbidden(string role)
    {
        var result = await Handle(new TestUser(teacherId, role), Students(Student().Id));

        Assert.Equal(SendCourseInvitationsError.Forbidden, result.Error);
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_AnotherTeacher_IsForbidden()
    {
        var result = await Handle(new TestUser(Guid.NewGuid(), "Teacher"), Students(Student().Id));

        Assert.Equal(SendCourseInvitationsError.Forbidden, result.Error);
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_UnknownCourse_IsNotFound()
    {
        var result = await Handler(Owner()).Handle(
            new SendCourseInvitationsCommand(Guid.NewGuid(), [Guid.NewGuid()], []), CancellationToken.None);

        Assert.Equal(SendCourseInvitationsError.NotFound, result.Error);
    }

    [Fact]
    public async Task Handle_DraftCourse_IsNotPublished()
    {
        var draft = Course.Create("Draft", null, teacherId, Now);
        courses.Setup(x => x.GetByIdAsync(draft.Id, It.IsAny<CancellationToken>())).ReturnsAsync(draft);

        var result = await Handler(Owner()).Handle(
            new SendCourseInvitationsCommand(draft.Id, [Student().Id], []), CancellationToken.None);

        Assert.Equal(SendCourseInvitationsError.CourseNotPublished, result.Error);
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_StartedCourse_IsRefused()
    {
        sessions.Setup(x => x.HasStartedSessionAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var result = await Handle(Owner(), Students(Student().Id));

        Assert.Equal(SendCourseInvitationsError.CourseStarted, result.Error);
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_InvitesStudents_AndReportsEachRowInOrder()
    {
        var ana = Student("Ana");
        var bob = Student("Bob");
        var enrolledStudent = Student("Enrolled");
        enrolled.Add(enrolledStudent.Id);

        var result = await Handle(Owner(), Students(ana.Id, enrolledStudent.Id, bob.Id));

        Assert.True(result.Succeeded);
        Assert.Equal(
            [InvitationOutcome.Invited, InvitationOutcome.AlreadyEnrolled, InvitationOutcome.Invited],
            result.Results!.Select(row => row.Outcome));
        Assert.Equal([ana.Id, enrolledStudent.Id, bob.Id], result.Results!.Select(row => row.StudentId!.Value));
        Assert.Equal(2, result.Invited);
        Assert.Equal(1, result.Skipped);
        Assert.Equal(198, result.RemainingToday);

        Assert.Equal(2, added.Count);
        Assert.All(added, invitation =>
        {
            Assert.Equal(InvitationStatus.Pending, invitation.Status);
            Assert.Equal(teacherId, invitation.InvitedByTeacherId);
            Assert.Equal(Now, invitation.CreatedAt);
        });

        var invitedRow = result.Results![0];
        Assert.Equal(added.Single(invitation => invitation.StudentId == ana.Id).Id, invitedRow.InvitationId);
        Assert.StartsWith($"/catalog/{course.Id}?invitation=", invitedRow.Link);
        var token = invitedRow.Link!.Split("invitation=")[1];
        Assert.Equal(InvitationTokens.Hash(token), added.Single(invitation => invitation.StudentId == ana.Id).TokenHash);

        Assert.Null(result.Results[1].Link);
        Assert.Null(result.Results[1].InvitationId);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_DeliversANotificationAndAnEmail_EvenWithEmailTurnedOff()
    {
        var ana = Student("Ana");

        await Handle(Owner(), Students(ana.Id));

        var request = Assert.Single(published);
        Assert.Equal(NotificationType.InvitationReceived, request.Type);
        Assert.Equal([ana.Id], request.RecipientIds);
        Assert.Null(request.Email);
        var payload = Assert.IsType<InvitationReceivedPayload>(request.Payload);
        Assert.Equal(added.Single().Id, payload.InvitationId);
        Assert.Equal("Algebra", payload.CourseTitle);
        Assert.Equal("Ion Teacher", payload.InvitedByName);

        var email = Assert.Single(emails);
        Assert.Equal(ana.Email, email.To.Address);
        Assert.Equal("ro", email.Options!.Language);
        Assert.Equal("Ana", email.Message.RecipientName);
        Assert.Equal("Ion Teacher", email.Message.TeacherName);
        Assert.StartsWith($"/catalog/{course.Id}?invitation=", email.Message.InvitationPath);
    }

    [Fact]
    public async Task Handle_DuplicateIds_AreInvitedOnce()
    {
        var ana = Student("Ana");

        var result = await Handle(Owner(), Students(ana.Id, ana.Id));

        Assert.Single(added);
        Assert.All(result.Results!, row => Assert.Equal(InvitationOutcome.Invited, row.Outcome));
        Assert.Equal(result.Results![0].InvitationId, result.Results[1].InvitationId);
        Assert.Single(published);
        Assert.Single(emails);
    }

    [Fact]
    public async Task Handle_IdsThatAreNotActiveStudents_AreSkipped()
    {
        var teacher = Account("Other Teacher", isStudent: false);
        var inactive = Student("Gone", isActive: false);

        var result = await Handle(Owner(), Students(teacher.Id, inactive.Id, Guid.NewGuid()));

        Assert.All(result.Results!, row => Assert.Equal(InvitationOutcome.NotAStudent, row.Outcome));
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_PendingAndDeclined_AreSkipped()
    {
        var pending = Student("Pending");
        var declined = Student("Declined");
        var revoked = Student("Revoked");
        existing.Add(CourseInvitation.CreateForStudent(course.Id, teacherId, pending.Id, Hash(), Now.AddDays(-1)));
        var decline = CourseInvitation.CreateForStudent(course.Id, teacherId, declined.Id, Hash(), Now.AddDays(-1));
        decline.Decline(Now.AddHours(-1));
        existing.Add(decline);
        var revoke = CourseInvitation.CreateForStudent(course.Id, teacherId, revoked.Id, Hash(), Now.AddDays(-1));
        revoke.Revoke(Now.AddHours(-1));
        existing.Add(revoke);

        var result = await Handle(Owner(), Students(pending.Id, declined.Id, revoked.Id));

        Assert.Equal(
            [InvitationOutcome.AlreadyInvited, InvitationOutcome.Declined, InvitationOutcome.Invited],
            result.Results!.Select(row => row.Outcome));
        Assert.Equal(revoked.Id, Assert.Single(added).StudentId);
    }

    [Fact]
    public async Task Handle_OverTheDailyLimit_RefusesEverything()
    {
        createdToday = 199;

        var result = await Handle(Owner(), Students(Student("A").Id, Student("B").Id));

        Assert.Equal(SendCourseInvitationsError.DailyLimitReached, result.Error);
        Assert.Equal(1, result.RemainingToday);
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_ExactlyAtTheDailyLimit_Succeeds()
    {
        createdToday = 198;

        var result = await Handle(Owner(), Students(Student("A").Id, Student("B").Id));

        Assert.True(result.Succeeded);
        Assert.Equal(0, result.RemainingToday);
    }

    [Fact]
    public async Task Handle_OnlySkippedRows_DoesNotSave()
    {
        var enrolledStudent = Student("Enrolled");
        enrolled.Add(enrolledStudent.Id);
        createdToday = 200;

        var result = await Handle(Owner(), Students(enrolledStudent.Id));

        Assert.True(result.Succeeded);
        Assert.Equal(0, result.Invited);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_RaceOnTheUniqueIndex_IsAConcurrentChange()
    {
        unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UniqueConstraintViolationException("IX_CourseInvitations_CourseId_StudentId_Pending", new Exception()));

        var result = await Handle(Owner(), Students(Student("Ana").Id));

        Assert.Equal(SendCourseInvitationsError.ConcurrentChange, result.Error);
        unitOfWork.Verify(x => x.DiscardChanges(), Times.Once);
    }

    // US2: invitations by email.
    [Fact]
    public async Task Handle_Emails_AreNormalizedDeduplicatedAndChecked()
    {
        var result = await Handle(Owner(), Emails("E@Example.com", " e@example.com ", "not-an-email"));

        Assert.Equal(
            [InvitationOutcome.Invited, InvitationOutcome.Invited, InvitationOutcome.InvalidEmail],
            result.Results!.Select(row => row.Outcome));
        Assert.Equal(["E@Example.com", " e@example.com ", "not-an-email"], result.Results!.Select(row => row.Email));
        Assert.Equal("e@example.com", Assert.Single(added).Email);
        Assert.Null(added.Single().StudentId);

        Assert.Empty(published);
        var email = Assert.Single(emails);
        Assert.Equal("e@example.com", email.To.Address);
        Assert.Equal(EmailLanguages.En, email.Options!.Language);
        Assert.Null(email.Message.RecipientName);
    }

    [Fact]
    public async Task Handle_AStudentsAddress_BecomesAStudentInvitation()
    {
        var ana = Student("Ana");

        var result = await Handle(Owner(), Emails(ana.Email.ToUpperInvariant()));

        Assert.Equal(InvitationOutcome.Invited, Assert.Single(result.Results!).Outcome);
        Assert.Equal(ana.Id, Assert.Single(added).StudentId);
        Assert.Null(added.Single().Email);
        Assert.Single(published);
    }

    [Fact]
    public async Task Handle_AnotherAccountsAddress_IsNotAStudent()
    {
        var teacher = Account("Teacher B", isStudent: false);

        var result = await Handle(Owner(), Emails(teacher.Email));

        Assert.Equal(InvitationOutcome.NotAStudent, Assert.Single(result.Results!).Outcome);
        AssertNothingSaved();
    }

    [Fact]
    public async Task Handle_SameStudentByIdAndByEmail_IsOneTarget()
    {
        var ana = Student("Ana");

        var result = await Handler(Owner()).Handle(
            new SendCourseInvitationsCommand(course.Id, [ana.Id], [ana.Email]), CancellationToken.None);

        Assert.Single(added);
        Assert.Equal(2, result.Results!.Count);
        Assert.All(result.Results, row => Assert.Equal(InvitationOutcome.Invited, row.Outcome));
        Assert.Equal(result.Results[0].InvitationId, result.Results[1].InvitationId);
    }

    [Fact]
    public async Task Handle_EmailDeclinedOrPending_IsSkipped()
    {
        var declined = CourseInvitation.CreateForEmail(course.Id, teacherId, "gone@example.com", Hash(), Now.AddDays(-1));
        declined.Decline(Now.AddHours(-2));
        existing.Add(declined);
        existing.Add(CourseInvitation.CreateForEmail(course.Id, teacherId, "wait@example.com", Hash(), Now.AddDays(-1)));

        var result = await Handle(Owner(), Emails("gone@example.com", "wait@example.com"));

        Assert.Equal(
            [InvitationOutcome.Declined, InvitationOutcome.AlreadyInvited],
            result.Results!.Select(row => row.Outcome));
        AssertNothingSaved();
    }

    // Research R12: a student who declined the invitation sent to their address isn't invited again.
    [Fact]
    public async Task Handle_StudentWhoDeclinedByEmail_IsDeclined()
    {
        var ana = Student("Ana");
        var declined = CourseInvitation.CreateForEmail(course.Id, teacherId, ana.Email, Hash(), Now.AddDays(-1));
        declined.Decline(Now.AddHours(-2));
        existing.Add(declined);

        var result = await Handle(Owner(), Students(ana.Id));

        Assert.Equal(InvitationOutcome.Declined, Assert.Single(result.Results!).Outcome);
    }

    private SendCourseInvitationsCommand Students(params Guid[] ids) => new(course.Id, ids, []);

    private SendCourseInvitationsCommand Emails(params string[] addresses) => new(course.Id, [], addresses);

    private TestUser Owner() => new(teacherId, "Teacher");

    private Task<SendCourseInvitationsResult> Handle(ICurrentUser user, SendCourseInvitationsCommand command) =>
        Handler(user).Handle(command, CancellationToken.None);

    private SendCourseInvitationsCommandHandler Handler(ICurrentUser user) =>
        new(
            user,
            courses.Object,
            sessions.Object,
            invitations.Object,
            enrollments.Object,
            identity.Object,
            directory.Object,
            profiles.Object,
            publisher.Object,
            outbox.Object,
            unitOfWork.Object,
            new TestClock(Now));

    private AccountMatch Student(string name = "Student", bool isActive = true) => Account(name, isActive: isActive);

    private AccountMatch Account(string name, bool isStudent = true, bool isActive = true)
    {
        var account = new AccountMatch(
            Guid.NewGuid(), $"{name.ToLowerInvariant().Replace(' ', '.')}-{accounts.Count}@example.com", name, isActive, isStudent);
        accounts.Add(account);
        return account;
    }

    private static string Hash() => InvitationTokens.Create().Hash;

    private void AssertNothingSaved()
    {
        Assert.Empty(added);
        Assert.Empty(published);
        Assert.Empty(emails);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
