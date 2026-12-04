using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// Hands buffered jobs to Hangfire only after the business change commits (FR-002, research R3):
/// right after a successful save when no explicit transaction is open, otherwise after the
/// transaction commits. A failed save or a rollback discards them.
/// </summary>
public sealed class PendingJobsInterceptor(HangfireJobScheduler scheduler)
    : ISaveChangesInterceptor, IDbTransactionInterceptor
{
    public int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        HandOverIfCommitted(eventData.Context);
        return result;
    }

    public ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        HandOverIfCommitted(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public void SaveChangesFailed(DbContextErrorEventData eventData) => scheduler.Discard();

    public Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        scheduler.Discard();
        return Task.CompletedTask;
    }

    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) =>
        scheduler.HandOver();

    public Task TransactionCommittedAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        scheduler.HandOver();
        return Task.CompletedTask;
    }

    public void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) =>
        scheduler.Discard();

    public Task TransactionRolledBackAsync(
        DbTransaction transaction,
        TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        scheduler.Discard();
        return Task.CompletedTask;
    }

    public void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) =>
        scheduler.Discard();

    public Task TransactionFailedAsync(
        DbTransaction transaction,
        TransactionErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        scheduler.Discard();
        return Task.CompletedTask;
    }

    private void HandOverIfCommitted(DbContext? context)
    {
        // Inside an explicit transaction the save isn't committed yet: wait for TransactionCommitted.
        if (context?.Database.CurrentTransaction is null)
        {
            scheduler.HandOver();
        }
    }
}
