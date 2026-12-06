namespace EducationPlatform.Application.Common.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets every change not saved yet, for a use case that saves in parts and must go on after one
    /// part fails (011 research R6).
    /// </summary>
    void DiscardChanges();

    /// <summary>
    /// Runs <paramref name="work"/> in one database transaction: committed when it returns, rolled back
    /// when it throws (spec 012 research R5). Jobs scheduled inside are handed over after the commit.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default);
}
