using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseSessions.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Identity;
using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;

public sealed class GetCourseInvitationsQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ICourseSessionRepository sessionRepository,
    ICourseInvitationRepository invitationRepository,
    IUserProfileRepository userProfiles)
    : IRequestHandler<GetCourseInvitationsQuery, GetCourseInvitationsResult>
{
    public async Task<GetCourseInvitationsResult> Handle(
        GetCourseInvitationsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not { } userId ||
            !currentUser.IsInRole(IdentityRules.TeacherRole))
        {
            return GetCourseInvitationsResult.Failure(GetCourseInvitationsError.Forbidden);
        }

        var course = await courseRepository.GetByIdAsync(request.CourseId, cancellationToken);
        if (course is null)
        {
            return GetCourseInvitationsResult.Failure(GetCourseInvitationsError.NotFound);
        }

        if (course.TeacherId != userId)
        {
            return GetCourseInvitationsResult.Failure(GetCourseInvitationsError.Forbidden);
        }

        var started = await sessionRepository.HasStartedSessionAsync(course.Id, cancellationToken);

        // The filter is on the shown status, so it maps to stored statuses for exact paging.
        var storedStatuses = request.Status is { } shown
            ? InvitationValidity.StoredStatusesFor(shown, course.Status, started)
            : null;

        var (items, totalCount) = await invitationRepository.ListByCourseAsync(
            course.Id,
            storedStatuses,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        var names = await userProfiles.GetDisplayNamesAsync(
            items
                .SelectMany(invitation => new[] { invitation.StudentId, invitation.InvitedByTeacherId })
                .OfType<Guid>()
                .Distinct()
                .ToList(),
            cancellationToken);

        var rows = items
            .Select(invitation => new CourseInvitationListItem(
                invitation.Id,
                InvitationKinds.Of(invitation),
                invitation.StudentId is { } studentId ? names.GetValueOrDefault(studentId) : null,
                invitation.Email,
                InvitationValidity.ShownStatus(invitation.Status, course.Status, started),
                invitation.CreatedAt,
                invitation.RespondedAt,
                names.GetValueOrDefault(invitation.InvitedByTeacherId) ?? string.Empty))
            .ToList();

        return GetCourseInvitationsResult.Success(rows, totalCount, request.PageNumber, request.PageSize);
    }
}
