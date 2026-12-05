using EducationPlatform.Application.CourseInvitations.DTO;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.CourseInvitations.Interfaces;

public interface ICourseInvitationRepository
{
    void Add(CourseInvitation invitation);

    /// <summary>The invitation with this token hash, tracked for changes, with its course's state.</summary>
    Task<InvitationWithCourse?> GetByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default);

    /// <summary>The invitation, tracked for changes, with its course's state.</summary>
    Task<InvitationWithCourse?> GetByIdAsync(
        Guid invitationId,
        CancellationToken cancellationToken = default);

    /// <summary>The course's Pending invitations, tracked, to revoke or expire them in the caller's save (research R5).</summary>
    Task<IReadOnlyList<CourseInvitation>> GetPendingByCourseForUpdateAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);

    /// <summary>Invitations created for the course at or after <paramref name="since"/> (research R7).</summary>
    Task<int> CountCreatedSinceAsync(
        Guid courseId,
        DateTimeOffset since,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The course's invitations in any status whose student is in <paramref name="studentIds"/> or whose
    /// email is in <paramref name="emails"/> (research R6 step 6). Not tracked.
    /// </summary>
    Task<IReadOnlyList<CourseInvitation>> GetForTargetsAsync(
        Guid courseId,
        IReadOnlyCollection<Guid> studentIds,
        IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// A Pending invitation of the course for this user's ID or normalized email, tracked, oldest first
    /// (research R3 step 3).
    /// </summary>
    Task<CourseInvitation?> FindPendingForUserAsync(
        Guid courseId,
        Guid userId,
        string? normalizedEmail,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// One page of the course's invitations, newest first. <paramref name="storedStatuses"/>, when set,
    /// keeps only those stored statuses (an empty set gives an empty page).
    /// </summary>
    Task<(IReadOnlyList<CourseInvitation> Items, int TotalCount)> ListByCourseAsync(
        Guid courseId,
        IReadOnlyCollection<InvitationStatus>? storedStatuses,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The user's Pending invitations by ID or normalized email, newest first, at most
    /// <paramref name="max"/>, each with its course's state. Not tracked.
    /// </summary>
    Task<IReadOnlyList<InvitationWithCourse>> ListPendingForUserAsync(
        Guid userId,
        string? normalizedEmail,
        int max,
        CancellationToken cancellationToken = default);
}
