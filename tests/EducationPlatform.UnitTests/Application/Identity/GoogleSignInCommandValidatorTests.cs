using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;

namespace EducationPlatform.UnitTests.Application.Identity;

// 023 data-model.md GoogleSignInCommand.
public sealed class GoogleSignInCommandValidatorTests
{
    private readonly GoogleSignInCommandValidator validator = new();

    [Fact]
    public void ValidCommand_Passes()
    {
        Assert.True(validator.Validate(Command()).IsValid);
        Assert.True(validator.Validate(Command(language: null)).IsValid);
        Assert.True(validator.Validate(Command(language: string.Empty)).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ProviderKey_Required(string key) =>
        AssertInvalid(Command(key: key), nameof(GoogleSignInCommand.ProviderKey));

    [Fact]
    public void ProviderKey_TooLong_Fails() =>
        AssertInvalid(
            Command(key: new string('1', ExternalLoginProviders.MaxProviderKeyLength + 1)),
            nameof(GoogleSignInCommand.ProviderKey));

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Email_RequiredAndWellFormed(string email) =>
        AssertInvalid(Command(email: email), nameof(GoogleSignInCommand.Email));

    [Fact]
    public void Email_TooLong_Fails() =>
        AssertInvalid(
            Command(email: new string('a', IdentityRules.MaxEmailLength) + "@example.com"),
            nameof(GoogleSignInCommand.Email));

    [Theory]
    [InlineData("de")]
    [InlineData("EN")]
    public void PreferredLanguage_OnlyEnRoRu(string language) =>
        AssertInvalid(Command(language: language), nameof(GoogleSignInCommand.PreferredLanguage));

    private void AssertInvalid(GoogleSignInCommand command, string property)
    {
        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == property);
    }

    private static GoogleSignInCommand Command(
        string key = "1234567890",
        string email = "person@example.com",
        string? language = "ro") =>
        new(key, email, true, "Person", language);
}
