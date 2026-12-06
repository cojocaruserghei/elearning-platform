using EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 research R7: 005 FR-002 for the new password.</summary>
public sealed class ChangeMyPasswordCommandValidatorTests
{
    private readonly ChangeMyPasswordCommandValidator validator = new();

    [Fact]
    public void AValidNewPassword_IsValid() =>
        Assert.True(validator.Validate(new ChangeMyPasswordCommand("Current-Pass-1", "Brand-New-Pass-2")).IsValid);

    [Fact]
    public void AnEmptyCurrentPassword_IsRefused() =>
        Assert.False(validator.Validate(new ChangeMyPasswordCommand("", "Brand-New-Pass-2")).IsValid);

    [Theory]
    [InlineData("short1")]
    [InlineData("")]
    public void AWeakNewPassword_IsRefused(string newPassword) =>
        Assert.False(validator.Validate(new ChangeMyPasswordCommand("Current-Pass-1", newPassword)).IsValid);

    [Fact]
    public void TheSamePassword_IsRefused() =>
        Assert.False(validator.Validate(new ChangeMyPasswordCommand("Brand-New-Pass-2", "Brand-New-Pass-2")).IsValid);
}
