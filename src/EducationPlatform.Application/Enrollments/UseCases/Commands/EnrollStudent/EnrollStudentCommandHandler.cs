using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Enrollments.Exceptions;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using MediatR;

namespace EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;

/// <summary>
/// 002 enrollment, plus spec 008 research R3: a usable invitation for the student, given by token or
/// found by ID or email, is accepted in the same save, and it lifts a removal block (002 FR-006d).
/// 025: every successful enrollment notifies the course's teacher in the same save (research R1).
/// </summary>
public sealed class EnrollStudentCommandHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    ICourseInvitationRepository invitationRepository,
    ICourseSessionRepository sessionRepository,
    IIdentityService identityService,
    IEnrollmentNotifier enrollmentNotifier,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<EnrollStudentCommand, EnrollStudentResult>
{
    public async Task<EnrollStudentResult> Handle(
        EnrollStudentCommand request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is null ||
            !currentUser.IsInRole("Student"))
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(
            request.CourseId,
            cancellationToken);

        if (course is null)
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.CourseNotFound);
        }

        if (course.Status != CourseStatus.Published)
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.CourseNotAvailable);
        }

        var studentId = currentUser.UserId.Value;

        var existingEnrollment =
            await enrollmentRepository.GetByCourseAndStudentAsync(
                request.CourseId,
                studentId,
                cancellationToken);

        if (existingEnrollment?.Status == EnrollmentStatus.Active)
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.AlreadyEnrolled);
        }

        // 008 research R3 steps 2–3.
        var (invitation, invitationError, account) = await FindInvitationAsync(
            request,
            studentId,
            cancellationToken);

        if (invitationError is not null)
        {
            return EnrollStudentResult.Failure(invitationError.Value);
        }

        var now = timeProvider.GetUtcNow();

        if (existingEnrollment is not null)
        {
            if (existingEnrollment.IsBlocked)
            {
                // FR-006c: only staff can lift a removal block, unless an invitation does (FR-006d).
                if (invitation is null)
                {
                    return EnrollStudentResult.Failure(
                        EnrollStudentError.RemovedByStaff);
                }

                existingEnrollment.LiftRemovalBlock();
            }

            existingEnrollment.Reactivate(now);
            invitation?.Accept(now);
            await NotifyTeacherAsync(course, account, invitation, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return EnrollStudentResult.Success(existingEnrollment);
        }

        var enrollment = Enrollment.Create(
            request.CourseId,
            studentId,
            now);

        await enrollmentRepository.AddAsync(
            enrollment,
            cancellationToken);

        invitation?.Accept(now);
        await NotifyTeacherAsync(course, account, invitation, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateEnrollmentException)
        {
            return EnrollStudentResult.Failure(
                EnrollStudentError.AlreadyEnrolled);
        }

        return EnrollStudentResult.Success(enrollment);
    }

    // 025 research R7: the display name only, never the email address or user name (FR-002).
    private Task NotifyTeacherAsync(
        Course course,
        UserAccount? account,
        CourseInvitation? invitation,
        CancellationToken cancellationToken) =>
        enrollmentNotifier.StudentEnrolledAsync(
            course,
            account?.DisplayName,
            invitation is not null,
            cancellationToken);

    private async Task<(CourseInvitation? Invitation, EnrollStudentError? Error, UserAccount? Account)> FindInvitationAsync(
        EnrollStudentCommand request,
        Guid studentId,
        CancellationToken cancellationToken)
    {
        // Matching by email needs the address: one primary-key read per enroll (research R3).
        var account = await identityService.FindByIdAsync(studentId, cancellationToken);
        var email = account is null ? null : InvitationEmails.Normalize(account.Email);

        if (request.InvitationToken is not null)
        {
            if (!InvitationTokens.IsWellFormed(request.InvitationToken))
            {
                return (null, EnrollStudentError.InvitationNotValid, account);
            }

            var found = await invitationRepository.GetByTokenHashAsync(
                InvitationTokens.Hash(request.InvitationToken),
                cancellationToken);

            if (found is null || found.Invitation.CourseId != request.CourseId)
            {
                return (null, EnrollStudentError.InvitationNotValid, account);
            }

            if (!found.Invitation.IsFor(studentId, email))
            {
                return (null, EnrollStudentError.InvitationForAnotherUser, account);
            }

            return found.IsUsable
                ? (found.Invitation, null, account)
                : (null, EnrollStudentError.InvitationNotValid, account);
        }

        var pending = await invitationRepository.FindPendingForUserAsync(
            request.CourseId,
            studentId,
            email,
            cancellationToken);

        if (pending is null)
        {
            return (null, null, account);
        }

        // The course is Published here; a started session ends every invitation (003 FR-017).
        var started = await sessionRepository.HasStartedSessionAsync(request.CourseId, cancellationToken);

        return started ? (null, null, account) : (pending, null, account);
    }
}
