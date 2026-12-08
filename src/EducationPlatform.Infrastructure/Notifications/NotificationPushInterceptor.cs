using System.Data.Common;
using EducationPlatform.Application.Notifications.DTO;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>
/// 022 research R2: pushes added and combined notifications to their recipients only after the change
/// commits, like <see cref="Jobs.PendingJobsInterceptor"/>: right after a successful save when no explicit
/// transaction is open, otherwise after the transaction commits. A failed save or a rollback drops them.
/// A failed push is logged with the ids only and never fails the save.
/// </summary>
public sealed class NotificationPushInterceptor(
    INotificationRealtime realtime,
    ILogger<NotificationPushInterceptor> logger)
    : ISaveChangesInterceptor, IDbTransactionInterceptor
{
    // Keyed by id: a notification added and then combined before the commit is pushed once, as added.
    private readonly Dictionary<Guid, Pending> pending = [];

    public InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return result;
    }

    public ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (IsCommitted(eventData.Context))
        {
            PushAsync().GetAwaiter().GetResult();
        }

        return result;
    }

    public async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (IsCommitted(eventData.Context))
        {
            await PushAsync();
        }

        return result;
    }

    public void SaveChangesFailed(DbContextErrorEventData eventData) => pending.Clear();

    public Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        pending.Clear();
        return Task.CompletedTask;
    }

    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) =>
        PushAsync().GetAwaiter().GetResult();

    public Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default) =>
        PushAsync();

    public void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) =>
        pending.Clear();

    public Task TransactionRolledBackAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        pending.Clear();
        return Task.CompletedTask;
    }

    public void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) =>
        pending.Clear();

    public Task TransactionFailedAsync(
        DbTransaction transaction,
        TransactionErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        pending.Clear();
        return Task.CompletedTask;
    }

    // Inside an explicit transaction the save isn't committed yet: wait for TransactionCommitted.
    private static bool IsCommitted(DbContext? context) => context?.Database.CurrentTransaction is null;

    private void Collect(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries<Notification>())
        {
            var notification = entry.Entity;

            if (entry.State == EntityState.Added)
            {
                pending[notification.Id] = new Pending(ToPush(notification), IsNew: true);
            }
            else if (entry.State == EntityState.Modified && notification.ReadAt is null && PayloadChanged(entry))
            {
                var isNew = pending.TryGetValue(notification.Id, out var earlier) && earlier.IsNew;
                pending[notification.Id] = new Pending(ToPush(notification), isNew);
            }
        }
    }

    private static bool PayloadChanged(EntityEntry<Notification> entry)
    {
        var payload = entry.Property(notification => notification.PayloadJson);
        return payload.IsModified && !string.Equals(
            payload.OriginalValue,
            payload.CurrentValue,
            StringComparison.Ordinal);
    }

    private static RealtimeNotification ToPush(Notification notification) =>
        new(
            notification.UserId,
            new NotificationItem(
                notification.Id,
                notification.Type,
                notification.PayloadJson,
                notification.CreatedAt,
                notification.ReadAt));

    private async Task PushAsync()
    {
        if (pending.Count == 0)
        {
            return;
        }

        var batch = pending.Values.ToList();
        pending.Clear();

        var created = batch.Where(item => item.IsNew).Select(item => item.Notification).ToList();
        var updated = batch.Where(item => !item.IsNew).Select(item => item.Notification).ToList();

        // The request may already be ending: the change is committed, so the push uses no request token.
        await SendAsync(created, realtime.NotificationsCreatedAsync);
        await SendAsync(updated, realtime.NotificationsUpdatedAsync);
    }

    private async Task SendAsync(
        List<RealtimeNotification> notifications,
        Func<IReadOnlyCollection<RealtimeNotification>, CancellationToken, Task> send)
    {
        if (notifications.Count == 0)
        {
            return;
        }

        try
        {
            await send(notifications, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "Could not push notifications {NotificationIds}.",
                string.Join(",", notifications.Select(item => item.Notification.Id)));
        }
    }

    private sealed record Pending(RealtimeNotification Notification, bool IsNew);
}
