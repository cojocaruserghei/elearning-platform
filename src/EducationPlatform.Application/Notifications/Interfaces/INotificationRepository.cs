using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Notifications.Interfaces;

public interface INotificationRepository
{
    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// The unread notification of the user with this type and combine key created at or after
    /// <paramref name="since"/>, tracked, including one added in this unit of work (research R7).
    /// </summary>
    Task<Notification?> FindOpenCombinableAsync(
        Guid userId,
        NotificationType type,
        string combineKey,
        DateTimeOffset since,
        CancellationToken cancellationToken = default);

    /// <summary>The user's notifications, newest first (<c>CreatedAt</c>, then <c>Id</c>, descending).</summary>
    Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPageForUserAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The notification, tracked, only if it belongs to <paramref name="userId"/> (research R11).</summary>
    Task<Notification?> GetForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Marks every unread notification of the user read, at once (not in the unit of work).</summary>
    Task<int> MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default);

    /// <summary>Which of <paramref name="dedupKeys"/> are already stored.</summary>
    Task<IReadOnlySet<string>> GetExistingDedupKeysAsync(
        IReadOnlyCollection<string> dedupKeys,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes up to <paramref name="batchSize"/> notifications created before <paramref name="cutoff"/>.</summary>
    Task<int> DeleteCreatedBeforeAsync(
        DateTimeOffset cutoff,
        int batchSize,
        CancellationToken cancellationToken = default);
}
