using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Emails;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Application.Notifications.Payloads;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;
using INotificationPublisher = EducationPlatform.Application.Notifications.Interfaces.INotificationPublisher;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;

/// <summary>
/// Spec 008 research R6: checks every recipient with a fixed number of queries, creates the new
/// invitations, and queues their notifications and emails, all in one save.
/// </summary>
public sealed class SendCourseInvitationsCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository sessionRepository,
    ICourseInvitationRepository invitationRepository,
    IEnrollmentRepository enrollmentRepository,
    IIdentityService identityService,
    IRecipientDirectory recipientDirectory,
    IUserProfileRepository userProfiles,
    INotificationPublisher notificationPublisher,
    IEmailOutbox emailOutbox,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<SendCourseInvitationsCommand, SendCourseInvitationsResult>
{
    public async Task<SendCourseInvitationsResult> Handle(
        SendCourseInvitationsCommand request,
        CancellationToken cancellationToken)
    {
        // Step 1: only the course's teacher; Admins too get Forbidden (FR-001).
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not { } userId ||
            !currentUser.IsInRole(IdentityRules.TeacherRole))
        {
            return SendCourseInvitationsResult.Failure(SendCourseInvitationsError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(request.CourseId, cancellationToken);
        if (course is null)
        {
            return SendCourseInvitationsResult.Failure(SendCourseInvitationsError.NotFound);
        }

        if (course.TeacherId != userId)
        {
            return SendCourseInvitationsResult.Failure(SendCourseInvitationsError.Forbidden);
        }

        if (course.Status != CourseStatus.Published)
        {
            return SendCourseInvitationsResult.Failure(SendCourseInvitationsError.CourseNotPublished);
        }

        if (await sessionRepository.HasStartedSessionAsync(course.Id, cancellationToken))
        {
            return SendCourseInvitationsResult.Failure(SendCourseInvitationsError.CourseStarted);
        }

        // Steps 2–5: one row per input, each resolved to a target or a skip outcome.
        var rows = await ResolveAsync(request, cancellationToken);
        var targets = rows
            .Where(row => row.Target is not null)
            .Select(row => row.Target!)
            .DistinctBy(target => target.Key)
            .ToList();

        // Step 6: classify every target with two queries.
        await ClassifyAsync(course.Id, targets, cancellationToken);
        var newTargets = targets.Where(target => target.Outcome == InvitationOutcome.Invited).ToList();

        // Step 7: the daily limit refuses the whole request (research R7).
        var now = timeProvider.GetUtcNow();
        var dayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var createdToday = await invitationRepository.CountCreatedSinceAsync(course.Id, dayStart, cancellationToken);
        var remaining = Math.Max(0, InvitationRules.MaxNewInvitationsPerCoursePerDay - createdToday);

        if (newTargets.Count > remaining)
        {
            return SendCourseInvitationsResult.DailyLimit(remaining);
        }

        // Step 8: create, deliver, save.
        foreach (var target in newTargets)
        {
            var (token, hash) = InvitationTokens.Create();

            target.Invitation = target.StudentId is { } studentId
                ? CourseInvitation.CreateForStudent(course.Id, course.TeacherId, studentId, hash, now)
                : CourseInvitation.CreateForEmail(course.Id, course.TeacherId, target.Email!, hash, now);
            target.Link = InvitationRules.LinkPath(course.Id, token);

            invitationRepository.Add(target.Invitation);
        }

        if (newTargets.Count > 0)
        {
            await DeliverAsync(course, newTargets, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueConstraintViolationException)
            {
                // Research R8: another send won the race for one of these targets. Nothing was saved.
                unitOfWork.DiscardChanges();
                return SendCourseInvitationsResult.Failure(SendCourseInvitationsError.ConcurrentChange);
            }
        }

        var results = rows
            .Select(row => row.Target is { } target
                ? new InvitationRecipientResult(
                    row.InputStudentId,
                    row.InputEmail,
                    target.Outcome,
                    target.Invitation?.Id,
                    target.Link)
                : new InvitationRecipientResult(row.InputStudentId, row.InputEmail, row.Outcome, null, null))
            .ToArray();

        return SendCourseInvitationsResult.Success(results, remaining - newTargets.Count);
    }

    private async Task<IReadOnlyList<Row>> ResolveAsync(
        SendCourseInvitationsCommand request,
        CancellationToken cancellationToken)
    {
        var targets = new Dictionary<string, Target>(StringComparer.Ordinal);

        Target TargetFor(AccountMatch? student, string? email)
        {
            var key = student is not null ? $"student:{student.Id}" : $"email:{email}";
            if (!targets.TryGetValue(key, out var target))
            {
                target = new Target(key, student?.Id, student?.Email ?? email, student);
                targets.Add(key, target);
            }

            return target;
        }

        // Step 4: student IDs that aren't Active Students are skipped.
        var idMatches = (await identityService.FindByIdsAsync(request.StudentIds.Distinct().ToArray(), cancellationToken))
            .ToDictionary(match => match.Id);

        // Steps 2–3: normalize the emails; an Active Student's address becomes a student target.
        var normalized = request.Emails
            .Select(email => InvitationEmails.Normalize(email))
            .ToArray();
        var validEmails = normalized.Where(InvitationEmails.IsValid).Distinct().ToArray();
        var emailMatches = (await identityService.FindByEmailsAsync(validEmails, cancellationToken))
            .GroupBy(match => match.Email)
            .ToDictionary(group => group.Key, group => group.First());

        var rows = new List<Row>();

        foreach (var studentId in request.StudentIds)
        {
            rows.Add(idMatches.TryGetValue(studentId, out var match) && match.IsActiveStudent
                ? new Row(studentId, null, InvitationOutcome.Invited, TargetFor(match, null))
                : new Row(studentId, null, InvitationOutcome.NotAStudent, null));
        }

        for (var index = 0; index < request.Emails.Count; index++)
        {
            var input = request.Emails[index];
            var email = normalized[index];

            if (!InvitationEmails.IsValid(email))
            {
                rows.Add(new Row(null, input, InvitationOutcome.InvalidEmail, null));
            }
            else if (emailMatches.TryGetValue(email, out var account))
            {
                rows.Add(account.IsActiveStudent
                    ? new Row(null, input, InvitationOutcome.Invited, TargetFor(account, null))
                    : new Row(null, input, InvitationOutcome.NotAStudent, null));
            }
            else
            {
                rows.Add(new Row(null, input, InvitationOutcome.Invited, TargetFor(null, email)));
            }
        }

        return rows;
    }

    private async Task ClassifyAsync(Guid courseId, IReadOnlyList<Target> targets, CancellationToken cancellationToken)
    {
        if (targets.Count == 0)
        {
            return;
        }

        var enrolled = (await enrollmentRepository.GetActiveStudentIdsAsync(courseId, cancellationToken)).ToHashSet();

        var studentIds = targets.Where(target => target.StudentId is not null).Select(target => target.StudentId!.Value).ToArray();
        var emails = targets.Where(target => !string.IsNullOrEmpty(target.Email)).Select(target => target.Email!).ToArray();
        var existing = await invitationRepository.GetForTargetsAsync(courseId, studentIds, emails, cancellationToken);

        foreach (var target in targets)
        {
            // A student is matched by ID and by their address, so an invitation sent to the address
            // before they registered counts too (research R6 step 6, R12).
            var theirs = existing
                .Where(invitation =>
                    (target.StudentId is not null && invitation.StudentId == target.StudentId) ||
                    (target.Email is not null && invitation.Email == target.Email))
                .ToList();

            target.Outcome =
                target.StudentId is { } id && enrolled.Contains(id) ? InvitationOutcome.AlreadyEnrolled :
                theirs.Any(invitation => invitation.Status == InvitationStatus.Pending) ? InvitationOutcome.AlreadyInvited :
                theirs.Any(invitation => invitation.Status == InvitationStatus.Declined) ? InvitationOutcome.Declined :
                InvitationOutcome.Invited;
        }
    }

    // FR-010, FR-011: an email for every new invitation, whatever the email choice, and an in-app
    // notification for registered students. Both are added before the caller's save.
    private async Task DeliverAsync(Course course, IReadOnlyList<Target> newTargets, CancellationToken cancellationToken)
    {
        var teacherName = await userProfiles.GetDisplayNameAsync(course.TeacherId, cancellationToken) ?? string.Empty;

        var studentIds = newTargets
            .Where(target => target.StudentId is not null)
            .Select(target => target.StudentId!.Value)
            .ToArray();
        var recipients = studentIds.Length == 0
            ? new Dictionary<Guid, Recipient>()
            : (await recipientDirectory.GetActiveRecipientsAsync(studentIds, cancellationToken))
                .ToDictionary(recipient => recipient.UserId);

        foreach (var target in newTargets)
        {
            var invitation = target.Invitation!;

            if (target.StudentId is { } studentId)
            {
                await notificationPublisher.PublishAsync(
                    new NotificationRequest(
                        NotificationType.InvitationReceived,
                        [studentId],
                        InvitationReceivedPayload.Create(invitation.Id, course.Id, course.Title, teacherName)),
                    cancellationToken);

                var recipient = recipients.GetValueOrDefault(studentId);
                var address = recipient?.Email ?? target.Email;
                if (string.IsNullOrEmpty(address))
                {
                    continue;
                }

                var name = recipient?.DisplayName ?? target.Student?.DisplayName;
                emailOutbox.Enqueue(
                    new CourseInvitationEmail(name, course.Title, teacherName, target.Link!),
                    new EmailRecipient(address, name),
                    new EmailOptions(recipient?.PreferredLanguage));
            }
            else
            {
                emailOutbox.Enqueue(
                    new CourseInvitationEmail(null, course.Title, teacherName, target.Link!),
                    new EmailRecipient(target.Email!),
                    new EmailOptions(EmailLanguages.En));
            }
        }
    }

    private sealed record Row(Guid? InputStudentId, string? InputEmail, InvitationOutcome Outcome, Target? Target);

    private sealed class Target(string key, Guid? studentId, string? email, AccountMatch? student)
    {
        public string Key { get; } = key;

        public Guid? StudentId { get; } = studentId;

        /// <summary>The student's address, or the invited address. Normalized.</summary>
        public string? Email { get; } = email;

        public AccountMatch? Student { get; } = student;

        public InvitationOutcome Outcome { get; set; } = InvitationOutcome.Invited;

        public CourseInvitation? Invitation { get; set; }

        public string? Link { get; set; }
    }
}
