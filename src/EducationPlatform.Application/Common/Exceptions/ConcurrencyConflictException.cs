namespace EducationPlatform.Application.Common.Exceptions;

/// <summary>
/// Thrown by <c>IUnitOfWork.SaveChangesAsync</c> when a row changed after it was read, so a handler can
/// turn the lost race into a 409 without referencing EF Core.
/// </summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception(
        "The data was changed by another request after it was read.",
        innerException);
