using EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;
using EducationPlatform.Domain.Enums;

namespace EducationPlatform.UnitTests.Application.CourseSessions;

/// <summary>003 FR-013 (range) and spec 010 research R1 (several statuses).</summary>
public sealed class GetMyCourseSessionsQueryValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    private readonly GetMyCourseSessionsQueryValidator validator = new();

    [Theory]
    [InlineData(1, true)]
    [InlineData(62, true)]
    [InlineData(63, false)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void Range_IsPositiveAndAtMost62Days(int days, bool isValid)
    {
        Assert.Equal(isValid, validator.Validate(new GetMyCourseSessionsQuery(Now, Now.AddDays(days))).IsValid);
    }

    [Fact]
    public void Range_OneSecondOver62Days_IsInvalid()
    {
        var query = new GetMyCourseSessionsQuery(Now, Now.AddDays(62).AddSeconds(1));

        Assert.False(validator.Validate(query).IsValid);
    }

    [Fact]
    public void MissingBounds_AreInvalid()
    {
        var result = validator.Validate(new GetMyCourseSessionsQuery(null, null));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetMyCourseSessionsQuery.From));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(GetMyCourseSessionsQuery.To));
    }

    [Fact]
    public void Statuses_NullOrEmpty_AreValid()
    {
        Assert.True(validator.Validate(new GetMyCourseSessionsQuery(Now, Now.AddDays(1), null)).IsValid);
        Assert.True(validator.Validate(new GetMyCourseSessionsQuery(Now, Now.AddDays(1), [])).IsValid);
    }

    [Fact]
    public void Statuses_SeveralAndRepeated_AreValid()
    {
        var query = new GetMyCourseSessionsQuery(
            Now,
            Now.AddDays(1),
            [CourseSessionStatus.Scheduled, CourseSessionStatus.Live, CourseSessionStatus.Scheduled]);

        Assert.True(validator.Validate(query).IsValid);
    }

    [Fact]
    public void Statuses_AnUnknownValue_IsInvalid()
    {
        var query = new GetMyCourseSessionsQuery(
            Now,
            Now.AddDays(1),
            [CourseSessionStatus.Live, (CourseSessionStatus)99]);

        Assert.False(validator.Validate(query).IsValid);
    }
}
