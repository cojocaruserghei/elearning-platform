using EducationPlatform.Application.Identity.UseCases.Commands.Register;

namespace EducationPlatform.UnitTests.Application.Identity;

/// <summary>014 research R8: the UI language is saved at registration.</summary>
public sealed class RegisterCommandValidatorTests
{
    private const string Password = "Password-1234";

    private readonly RegisterCommandValidator validator = new();

    [Theory]
    [InlineData(null)]
    [InlineData("en")]
    [InlineData("ro")]
    [InlineData("ru")]
    public void SupportedLanguages_AreValid(string? language) =>
        Assert.True(validator.Validate(new RegisterCommand("new@example.com", Password, null, language)).IsValid);

    [Theory]
    [InlineData("de")]
    [InlineData("")]
    public void OtherLanguages_AreRefused(string language) =>
        Assert.False(validator.Validate(new RegisterCommand("new@example.com", Password, null, language)).IsValid);
}
