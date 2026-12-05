namespace EducationPlatform.UnitTests.Infrastructure.Email;

/// <summary>A clock the test moves by hand.</summary>
internal sealed class EmailTestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
