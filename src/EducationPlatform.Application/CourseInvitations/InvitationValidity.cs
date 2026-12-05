using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.CourseInvitations;

/// <summary>
/// Whether an invitation can be used now, and how a stored status is shown (research R4,
/// data-model.md "Validity"). A stored Pending invitation of a course that isn't Published is shown as
/// Revoked, and of a course with a Live or Completed session as Expired.
/// </summary>
public static class InvitationValidity
{
    public static bool IsCourseOpen(CourseStatus courseStatus, bool hasStartedSession) =>
        courseStatus == CourseStatus.Published && !hasStartedSession;

    public static bool IsUsable(InvitationStatus stored, CourseStatus courseStatus, bool hasStartedSession) =>
        stored == InvitationStatus.Pending && IsCourseOpen(courseStatus, hasStartedSession);

    public static InvitationStatus ShownStatus(
        InvitationStatus stored,
        CourseStatus courseStatus,
        bool hasStartedSession)
    {
        if (stored != InvitationStatus.Pending)
        {
            return stored;
        }

        if (courseStatus != CourseStatus.Published)
        {
            return InvitationStatus.Revoked;
        }

        return hasStartedSession ? InvitationStatus.Expired : InvitationStatus.Pending;
    }

    /// <summary>
    /// The stored statuses whose shown status is <paramref name="shown"/> for this course, so a filter on
    /// the shown status can run in the database. Empty when nothing can be shown that way.
    /// </summary>
    public static IReadOnlyCollection<InvitationStatus> StoredStatusesFor(
        InvitationStatus shown,
        CourseStatus courseStatus,
        bool hasStartedSession)
    {
        var pendingShownAs = ShownStatus(InvitationStatus.Pending, courseStatus, hasStartedSession);

        if (shown == InvitationStatus.Pending)
        {
            return pendingShownAs == InvitationStatus.Pending ? [InvitationStatus.Pending] : [];
        }

        return pendingShownAs == shown ? [shown, InvitationStatus.Pending] : [shown];
    }
}
