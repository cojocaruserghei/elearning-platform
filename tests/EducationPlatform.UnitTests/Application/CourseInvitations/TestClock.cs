namespace EducationPlatform.UnitTests.Application.CourseInvitations;

/// <summary>A clock fixed at one time, for the 008 handler tests.</summary>
public sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
