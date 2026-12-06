using EducationPlatform.Application.Profiles.UseCases.Commands.UpdateMyProfile;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 FR-002, FR-003; data-model.md <c>Bio</c> and <c>PreferredLanguage</c>.</summary>
public sealed class UpdateMyProfileCommandValidatorTests
{
    private readonly UpdateMyProfileCommandValidator validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("en")]
    [InlineData("ro")]
    [InlineData("ru")]
    public void SupportedLanguages_AreValid(string? language) =>
        Assert.True(validator.Validate(new UpdateMyProfileCommand("Ana", null, language)).IsValid);

    [Theory]
    [InlineData("de")]
    [InlineData("EN")]
    [InlineData("")]
    public void OtherLanguages_AreRefused(string language) =>
        Assert.False(validator.Validate(new UpdateMyProfileCommand("Ana", null, language)).IsValid);

    [Fact]
    public void Bio_Of500Characters_IsValid() =>
        Assert.True(validator.Validate(new UpdateMyProfileCommand("Ana", new string('b', 500), null)).IsValid);

    [Fact]
    public void Bio_Of500CharactersAndSpaces_IsValid() =>
        Assert.True(validator.Validate(new UpdateMyProfileCommand("Ana", $"  {new string('b', 500)}  ", null)).IsValid);

    [Fact]
    public void Bio_Of501Characters_IsRefused() =>
        Assert.False(validator.Validate(new UpdateMyProfileCommand("Ana", new string('b', 501), null)).IsValid);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankDisplayName_IsRefused(string displayName) =>
        Assert.False(validator.Validate(new UpdateMyProfileCommand(displayName, null, null)).IsValid);

    [Fact]
    public void DisplayName_Of256CharactersAfterTrimming_IsValid() =>
        Assert.True(validator.Validate(new UpdateMyProfileCommand($" {new string('a', 256)} ", null, null)).IsValid);

    [Fact]
    public void DisplayName_Of257Characters_IsRefused() =>
        Assert.False(validator.Validate(new UpdateMyProfileCommand(new string('a', 257), null, null)).IsValid);
}
