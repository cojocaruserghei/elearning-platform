using EducationPlatform.Application.CourseSessions.UseCases.Commands.CancelCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.CreateCourseSession;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.RescheduleCourseSession;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

/// <summary>
/// 003 FR-003a (no past start) and FR-014 (change reason).
/// </summary>
public sealed class CourseSessionValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly TimeProvider timeProvider;

    public CourseSessionValidatorTests()
    {
        var provider = new Mock<TimeProvider>();
        provider.Setup(x => x.GetUtcNow()).Returns(Now);
        timeProvider = provider.Object;
    }

    [Theory]
    [InlineData(0, true)] // starting right now is not in the past
    [InlineData(60, true)]
    [InlineData(-1, false)]
    public void Create_StartsAt_MustNotBeInThePast(int startsInMinutes, bool isValid)
    {
        var startsAt = Now.AddMinutes(startsInMinutes);
        var command = new CreateCourseSessionCommand(Guid.NewGuid(), "Lesson", null, startsAt, startsAt.AddHours(1));

        var result = new CreateCourseSessionCommandValidator(timeProvider).Validate(command);

        Assert.Equal(isValid, result.IsValid);
        Assert.Equal(!isValid, result.Errors.Any(error => error.PropertyName == nameof(command.StartsAt)));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public void Reschedule_StartsAt_MustNotBeInThePast(int startsInMinutes, bool isValid)
    {
        var startsAt = Now.AddMinutes(startsInMinutes);
        var command = new RescheduleCourseSessionCommand(Guid.NewGuid(), Guid.NewGuid(), startsAt, startsAt.AddHours(1), "Room change");

        var result = new RescheduleCourseSessionCommandValidator(timeProvider).Validate(command);

        Assert.Equal(isValid, result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Reschedule_Reason_IsRequired(string? reason)
    {
        var command = new RescheduleCourseSessionCommand(Guid.NewGuid(), Guid.NewGuid(), Now.AddDays(1), Now.AddDays(1).AddHours(1), reason!);

        var result = new RescheduleCourseSessionCommandValidator(timeProvider).Validate(command);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(command.Reason));
    }

    [Theory]
    [InlineData(500, true)]
    [InlineData(501, false)]
    public void Cancel_Reason_IsAtMost500Characters(int length, bool isValid)
    {
        var command = new CancelCourseSessionCommand(Guid.NewGuid(), Guid.NewGuid(), new string('r', length));

        var result = new CancelCourseSessionCommandValidator().Validate(command);

        Assert.Equal(isValid, result.IsValid);
    }

    [Fact]
    public void Cancel_Reason_IsRequired()
    {
        var command = new CancelCourseSessionCommand(Guid.NewGuid(), Guid.NewGuid(), " ");

        var result = new CancelCourseSessionCommandValidator().Validate(command);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(command.Reason));
    }
}
