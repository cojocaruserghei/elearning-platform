namespace EducationPlatform.UnitTests.Application.Catalog;

internal sealed class CatalogTestClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
