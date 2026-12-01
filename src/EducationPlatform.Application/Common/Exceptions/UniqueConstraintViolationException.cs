namespace EducationPlatform.Application.Common.Exceptions;

public sealed class UniqueConstraintViolationException(
    string constraintName,
    Exception innerException)
    : Exception(
        $"A unique constraint was violated: {constraintName}.",
        innerException)
{
    public string ConstraintName { get; } = constraintName;
}
