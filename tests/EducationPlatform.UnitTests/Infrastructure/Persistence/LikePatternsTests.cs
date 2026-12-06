using EducationPlatform.Infrastructure.Persistence;

namespace EducationPlatform.UnitTests.Infrastructure.Persistence;

public sealed class LikePatternsTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("algebra", "algebra")]
    [InlineData("100%", @"100\%")]
    [InlineData("a_b", @"a\_b")]
    [InlineData(@"c:\path", @"c:\\path")]
    [InlineData(@"\%_", @"\\\%\_")]
    public void Escape_EscapesBackslashPercentAndUnderscore(string value, string expected)
    {
        Assert.Equal(expected, LikePatterns.Escape(value));
    }

    [Fact]
    public void EscapeCharacter_IsBackslash()
    {
        Assert.Equal(@"\", LikePatterns.EscapeCharacter);
    }
}
