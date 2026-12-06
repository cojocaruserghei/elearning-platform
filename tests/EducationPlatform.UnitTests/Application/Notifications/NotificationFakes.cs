using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Notifications;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.Notifications;

/// <summary>An in-memory notification store; <see cref="Rows"/> holds saved and added rows alike.</summary>
internal sealed class FakeNotificationRepository : INotificationRepository
{
    public List<Notification> Rows { get; } = [];

    public HashSet<string> ExistingDedupKeys { get; } = new(StringComparer.Ordinal);

    public Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        Rows.Add(notification);
        return Task.CompletedTask;
    }

    public Task<Notification?> FindOpenCombinableAsync(
        Guid userId, NotificationType type, string combineKey, DateTimeOffset since,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Rows
            .Where(row => row.UserId == userId && row.Type == type && row.CombineKey == combineKey &&
                          row.ReadAt == null && row.CreatedAt >= since)
            .OrderByDescending(row => row.CreatedAt)
            .FirstOrDefault());

    public Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetPageForUserAsync(
        Guid userId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var own = Rows.Where(row => row.UserId == userId)
            .OrderByDescending(row => row.CreatedAt)
            .ThenByDescending(row => row.Id)
            .ToList();
        IReadOnlyList<Notification> page = own.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult((page, own.Count));
    }

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Rows.Count(row => row.UserId == userId && row.ReadAt == null));

    public Task<Notification?> GetForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Rows.SingleOrDefault(row => row.Id == id && row.UserId == userId));

    public Task<int> MarkAllReadAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        var unread = Rows.Where(row => row.UserId == userId && row.ReadAt == null).ToList();
        unread.ForEach(row => row.MarkRead(now));
        return Task.FromResult(unread.Count);
    }

    public Task<IReadOnlySet<string>> GetExistingDedupKeysAsync(
        IReadOnlyCollection<string> dedupKeys, CancellationToken cancellationToken = default)
    {
        IReadOnlySet<string> existing = dedupKeys
            .Where(key => ExistingDedupKeys.Contains(key) || Rows.Any(row => row.DedupKey == key))
            .ToHashSet(StringComparer.Ordinal);
        return Task.FromResult(existing);
    }

    public Task<int> DeleteCreatedBeforeAsync(DateTimeOffset cutoff, int batchSize, CancellationToken cancellationToken = default)
    {
        var old = Rows.Where(row => row.CreatedAt < cutoff).Take(batchSize).ToList();
        old.ForEach(row => Rows.Remove(row));
        return Task.FromResult(old.Count);
    }
}

/// <summary>Returns the known active users among those asked for, and records each call.</summary>
internal sealed class FakeRecipientDirectory : IRecipientDirectory
{
    public List<Recipient> Active { get; } = [];

    public HashSet<Guid> Inactive { get; } = [];

    public List<IReadOnlyCollection<Guid>> Calls { get; } = [];

    public Recipient Add(
        string name = "Ana",
        bool emailEnabled = true,
        string? language = null,
        string? email = null)
    {
        var recipient = new Recipient(
            Guid.NewGuid(),
            email ?? $"{name.ToLowerInvariant()}@example.com",
            name,
            language,
            emailEnabled);
        Active.Add(recipient);
        return recipient;
    }

    public Task<IReadOnlyList<Recipient>> GetActiveRecipientsAsync(
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        Calls.Add(userIds);
        IReadOnlyList<Recipient> found = Active.Where(recipient => userIds.Contains(recipient.UserId)).ToList();
        return Task.FromResult(found);
    }

    public Task<bool> ExistsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Active.Any(recipient => recipient.UserId == userId) || Inactive.Contains(userId));
}

/// <summary>Records each queued email; addresses ending in ".invalid" are refused like the real outbox.</summary>
internal sealed class RecordingEmailOutbox : IEmailOutbox
{
    public List<(object Message, string Template, EmailRecipient To, EmailOptions? Options)> Queued { get; } = [];

    public Guid Enqueue<TMessage>(TMessage message, EmailRecipient to, EmailOptions? options = null)
        where TMessage : IEmailMessage
    {
        if (to.Address.EndsWith(".invalid", StringComparison.Ordinal))
        {
            throw new ArgumentException("The recipient's email address is blank or malformed.", nameof(to));
        }

        Queued.Add((message!, TMessage.TemplateName, to, options));
        return Guid.NewGuid();
    }
}

internal sealed class FakeUnsubscribeLinks : IUnsubscribeLinks
{
    public UnsubscribeLinks For(Guid userId) => new(
        new Uri($"https://api.example.com/api/notifications/unsubscribe?token={userId:N}"),
        new Uri($"https://app.example.com/unsubscribe?token={userId:N}"));

    public Guid? Verify(string token) => Guid.TryParseExact(token, "N", out var userId) ? userId : null;
}

internal sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed record SampleNotificationEmail(string RecipientName) : IEmailMessage
{
    public static string TemplateName => "SampleNotification";
}

/// <summary>
/// In-memory preferences with a unit of work: <see cref="Saved"/> holds what was saved. Set
/// <see cref="RaceOnFirstAdd"/> to act like another request created the row first.
/// </summary>
internal sealed class FakePreferencesStore : INotificationPreferencesRepository, EducationPlatform.Application.Common.Interfaces.IUnitOfWork
{
    private NotificationPreferences? pending;

    public Dictionary<Guid, NotificationPreferences> Saved { get; } = [];

    public NotificationPreferences? RaceOnFirstAdd { get; set; }

    public int Saves { get; private set; }

    public Task<NotificationPreferences?> GetAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Saved.GetValueOrDefault(userId));

    public Task AddAsync(NotificationPreferences preferences, CancellationToken cancellationToken = default)
    {
        pending = preferences;
        return Task.CompletedTask;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (pending is not null && RaceOnFirstAdd is { } winner)
        {
            RaceOnFirstAdd = null;
            Saved[winner.UserId] = winner;
            throw new EducationPlatform.Application.Common.Exceptions.UniqueConstraintViolationException(
                NotificationConstraints.PreferencesPrimaryKey,
                new InvalidOperationException("duplicate key"));
        }

        if (pending is not null)
        {
            Saved[pending.UserId] = pending;
            pending = null;
        }

        Saves++;
        return Task.FromResult(1);
    }

    public void DiscardChanges() => pending = null;

    public Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default) =>
        work(cancellationToken);
}

/// <summary>Records jobs instead of handing them to Hangfire.</summary>
internal sealed class RecordingJobScheduler : EducationPlatform.Application.Common.Jobs.IJobScheduler
{
    public List<EducationPlatform.Application.Common.Jobs.IJob> Enqueued { get; } = [];

    public List<(EducationPlatform.Application.Common.Jobs.IJob Job, DateTimeOffset RunAt)> Scheduled { get; } = [];

    public void Enqueue<TJob>(TJob job)
        where TJob : EducationPlatform.Application.Common.Jobs.IJob =>
        Enqueued.Add(job);

    public void Schedule<TJob>(TJob job, DateTimeOffset runAt)
        where TJob : EducationPlatform.Application.Common.Jobs.IJob =>
        Scheduled.Add((job, runAt));
}
