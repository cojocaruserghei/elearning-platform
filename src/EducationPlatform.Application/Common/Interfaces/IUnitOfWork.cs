namespace EducationPlatform.Application.Common.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Forgets every change not saved yet, for a use case that saves in parts and must go on after one
    /// part fails (011 research R6).
    /// </summary>
    void DiscardChanges();
}
