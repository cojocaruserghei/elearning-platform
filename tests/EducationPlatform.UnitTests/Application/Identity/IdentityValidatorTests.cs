using EducationPlatform.Application.Identity.UseCases.Commands.Login;
using EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;
using EducationPlatform.Application.Identity.UseCases.Commands.Register;
using EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;
using EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;

namespace EducationPlatform.UnitTests.Application.Identity;

public sealed class IdentityValidatorTests
{
    private const string ValidPassword = "Valid-Password-1";

    [Fact]
    public void Register_ValidRequest_Passes()
    {
        var result = new RegisterCommandValidator().Validate(
            new RegisterCommand("new@example.com", ValidPassword, "New Student"));

        Assert.True(result.IsValid);
    }

    // 005 FR-002.
    [Theory]
    [InlineData("Short-Pass1")]
    [InlineData("no-digits-in-here")]
    [InlineData("NO-LOWERCASE-1234")]
    [InlineData("no-uppercase-1234")]
    [InlineData("")]
    public void Register_WeakPassword_Fails(string password)
    {
        var result = new RegisterCommandValidator().Validate(
            new RegisterCommand("new@example.com", password, null));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterCommand.Password));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Register_InvalidEmail_Fails(string email)
    {
        var result = new RegisterCommandValidator().Validate(
            new RegisterCommand(email, ValidPassword, null));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterCommand.Email));
    }

    // 005 Gap 14.
    [Fact]
    public void Register_DisplayNameOver256Characters_Fails()
    {
        var result = new RegisterCommandValidator().Validate(
            new RegisterCommand("new@example.com", ValidPassword, new string('a', 257)));

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterCommand.DisplayName));
    }

    [Fact]
    public void Register_DisplayNameOf256CharactersWithSpaces_Passes()
    {
        var result = new RegisterCommandValidator().Validate(
            new RegisterCommand("new@example.com", ValidPassword, $"  {new string('a', 256)}  "));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Login_EmptyFields_Fail()
    {
        var result = new LoginCommandValidator().Validate(new LoginCommand("", ""));

        Assert.Equal(2, result.Errors.Count);
    }

    // A missing refresh cookie is a 401 from the handler, not a validation error.
    [Fact]
    public void Refresh_MissingToken_Passes()
    {
        Assert.True(new RefreshTokensCommandValidator().Validate(new RefreshTokensCommand(null)).IsValid);
    }

    [Theory]
    [InlineData(new string[0], "A user must have at least one role.")]
    [InlineData(new[] { "Teacher", " teacher" }, "Role names must be unique.")]
    [InlineData(new[] { "" }, "Role names must not be empty.")]
    public void UpdateRoles_InvalidRoleList_Fails(string[] roles, string message)
    {
        var result = new UpdateUserRolesCommandValidator().Validate(
            new UpdateUserRolesCommand(Guid.NewGuid(), roles));

        Assert.Contains(result.Errors, error => error.ErrorMessage == message);
    }

    [Theory]
    [InlineData(0, 20, null, null)]
    [InlineData(1, 0, null, null)]
    [InlineData(1, 101, null, null)]
    [InlineData(1, 20, "Owner", null)]
    [InlineData(1, 20, null, "locked")]
    public void ListUsers_InvalidFilter_Fails(int page, int pageSize, string? role, string? status)
    {
        var result = new ListUsersQueryValidator().Validate(
            new ListUsersQuery(null, role, status, page, pageSize));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ListUsers_ValidFilter_Passes()
    {
        var result = new ListUsersQueryValidator().Validate(
            new ListUsersQuery("ana", "teacher", "Active", 1, 100));

        Assert.True(result.IsValid);
    }
}
