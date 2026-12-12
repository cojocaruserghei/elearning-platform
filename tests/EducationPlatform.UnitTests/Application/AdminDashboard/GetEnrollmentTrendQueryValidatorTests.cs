using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;

namespace EducationPlatform.UnitTests.Application.AdminDashboard;

public sealed class GetEnrollmentTrendQueryValidatorTests
{
    private readonly GetEnrollmentTrendQueryValidator validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Last30Days")]
    [InlineData("last12weeks")]
    [InlineData("LAST12MONTHS")]
    public void Range_KnownOrMissing_IsValid(string? range)
    {
        Assert.True(validator.Validate(new GetEnrollmentTrendQuery(range, "Europe/Chisinau")).IsValid);
    }

    // Numbers are refused although Enum.TryParse accepts them.
    [Theory]
    [InlineData("Last7Days")]
    [InlineData("1")]
    [InlineData("7")]
    public void Range_Unknown_IsInvalid(string range)
    {
        AssertOnlyError(new GetEnrollmentTrendQuery(range, "Europe/Chisinau"), nameof(GetEnrollmentTrendQuery.Range));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Mars/Olympus_Mons")]
    [InlineData("../../etc/passwd")]
    public void TimeZone_MissingOrUnknown_IsInvalid(string? timeZone)
    {
        AssertOnlyError(new GetEnrollmentTrendQuery(null, timeZone), nameof(GetEnrollmentTrendQuery.TimeZone));
    }

    [Fact]
    public void TimeZone_TooLong_IsInvalid()
    {
        AssertOnlyError(
            new GetEnrollmentTrendQuery(null, new string('a', GetEnrollmentTrendQueryValidator.MaxTimeZoneLength + 1)),
            nameof(GetEnrollmentTrendQuery.TimeZone));
    }

    private void AssertOnlyError(GetEnrollmentTrendQuery query, string property)
    {
        Assert.Equal(property, Assert.Single(validator.Validate(query).Errors).PropertyName);
    }
}
