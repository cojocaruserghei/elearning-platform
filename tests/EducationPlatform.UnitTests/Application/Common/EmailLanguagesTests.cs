using EducationPlatform.Application.Common.Email;

namespace EducationPlatform.UnitTests.Application.Common;

public sealed class EmailLanguagesTests
{
    [Theory]
    [InlineData("en", "en")]
    [InlineData("ro", "ro")]
    [InlineData("ru", "ru")]
    [InlineData("ro-MD", "ro")]
    [InlineData("RU", "ru")]
    [InlineData("ru_RU", "ru")]
    [InlineData(" ro ", "ro")]
    [InlineData(null, "en")]
    [InlineData("", "en")]
    [InlineData("  ", "en")]
    [InlineData("de", "en")]
    [InlineData("en-GB", "en")]
    public void Normalize_MapsToSupportedLanguage(string? input, string expected)
    {
        Assert.Equal(expected, EmailLanguages.Normalize(input));
    }
}
