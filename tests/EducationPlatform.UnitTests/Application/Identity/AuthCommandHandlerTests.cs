using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Commands.Login;
using EducationPlatform.Application.Identity.UseCases.Commands.Logout;
using EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;
using EducationPlatform.Application.Identity.UseCases.Commands.Register;
using Moq;

namespace EducationPlatform.UnitTests.Application.Identity;

public sealed class AuthCommandHandlerTests
{
    private readonly Mock<IIdentityService> identity = new(MockBehavior.Strict);
    private readonly Mock<IAuthTokenService> tokens = new(MockBehavior.Strict);

    [Fact]
    public async Task Login_RightPassword_IssuesTokens()
    {
        var userId = Guid.NewGuid();
        identity.Setup(x => x.CheckPasswordAsync("user@example.com", "secret", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        tokens.Setup(x => x.IssueAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Tokens);

        var result = await new LoginCommandHandler(identity.Object, tokens.Object)
            .Handle(new LoginCommand(" user@example.com ", "secret"), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Same(IdentityTestData.Tokens, result.Tokens);
    }

    [Fact]
    public async Task Login_AnyFailure_ReturnsInvalidCredentialsWithoutTokens()
    {
        identity.Setup(x => x.CheckPasswordAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);

        var result = await new LoginCommandHandler(identity.Object, tokens.Object)
            .Handle(new LoginCommand("user@example.com", "wrong"), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(LoginError.InvalidCredentials, result.Error);
        tokens.VerifyNoOtherCalls();
    }

    // 005 FR-001a: registering logs the user in.
    [Fact]
    public async Task Register_NewEmail_CreatesStudentWithTheEmailAsDisplayNameAndIssuesTokens()
    {
        var userId = Guid.NewGuid();
        identity.Setup(x => x.CreateStudentAsync(
                "new@example.com",
                "Password-1234",
                "new@example.com",
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        tokens.Setup(x => x.IssueAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Tokens);

        var result = await new RegisterCommandHandler(identity.Object, tokens.Object)
            .Handle(new RegisterCommand(" new@example.com ", "Password-1234", "   "), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Same(IdentityTestData.Tokens, result.Tokens);
    }

    [Fact]
    public async Task Register_TrimsTheDisplayName()
    {
        identity.Setup(x => x.CreateStudentAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                "Ana Popescu",
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());
        tokens.Setup(x => x.IssueAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Tokens);

        var result = await new RegisterCommandHandler(identity.Object, tokens.Object)
            .Handle(new RegisterCommand("ana@example.com", "Password-1234", " Ana Popescu "), CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Register_StoresThePreferredLanguage()
    {
        identity.Setup(x => x.CreateStudentAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                "ro",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());
        tokens.Setup(x => x.IssueAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Tokens);

        var result = await new RegisterCommandHandler(identity.Object, tokens.Object)
            .Handle(new RegisterCommand("ana@example.com", "Password-1234", null, "ro"), CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Register_EmailTaken_ReturnsEmailAlreadyRegistered()
    {
        identity.Setup(x => x.CreateStudentAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);

        var result = await new RegisterCommandHandler(identity.Object, tokens.Object)
            .Handle(new RegisterCommand("taken@example.com", "Password-1234", null), CancellationToken.None);

        Assert.Equal(RegisterError.EmailAlreadyRegistered, result.Error);
        tokens.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Refresh_NoToken_FailsWithoutTouchingTheStore(string? refreshToken)
    {
        var result = await new RefreshTokensCommandHandler(identity.Object, tokens.Object)
            .Handle(new RefreshTokensCommand(refreshToken), CancellationToken.None);

        Assert.Equal(RefreshTokensError.InvalidRefreshToken, result.Error);
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Refresh_TokenRejectedByTheStore_Fails()
    {
        tokens.Setup(x => x.RedeemAsync("old", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);

        var result = await new RefreshTokensCommandHandler(identity.Object, tokens.Object)
            .Handle(new RefreshTokensCommand("old"), CancellationToken.None);

        Assert.Equal(RefreshTokensError.InvalidRefreshToken, result.Error);
    }

    // 005 FR-005: inactive users can't refresh.
    [Fact]
    public async Task Refresh_InactiveUser_FailsWithoutIssuingTokens()
    {
        var userId = Guid.NewGuid();
        tokens.Setup(x => x.RedeemAsync("old", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        identity.Setup(x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Account(userId, isActive: false));

        var result = await new RefreshTokensCommandHandler(identity.Object, tokens.Object)
            .Handle(new RefreshTokensCommand("old"), CancellationToken.None);

        Assert.Equal(RefreshTokensError.InvalidRefreshToken, result.Error);
        tokens.Verify(x => x.IssueAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Refresh_ValidToken_RedeemsItAndIssuesNewTokens()
    {
        var userId = Guid.NewGuid();
        var sequence = new MockSequence();
        tokens.InSequence(sequence).Setup(x => x.RedeemAsync("old", It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        identity.Setup(x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Account(userId));
        tokens.InSequence(sequence).Setup(x => x.IssueAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Tokens);

        var result = await new RefreshTokensCommandHandler(identity.Object, tokens.Object)
            .Handle(new RefreshTokensCommand("old"), CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Same(IdentityTestData.Tokens, result.Tokens);
    }

    [Fact]
    public async Task Logout_WithToken_RevokesIt()
    {
        tokens.Setup(x => x.RevokeAsync("refresh", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await new LogoutCommandHandler(tokens.Object)
            .Handle(new LogoutCommand("refresh"), CancellationToken.None);

        tokens.Verify(x => x.RevokeAsync("refresh", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Logout_WithoutToken_DoesNothing()
    {
        await new LogoutCommandHandler(tokens.Object)
            .Handle(new LogoutCommand(null), CancellationToken.None);

        tokens.VerifyNoOtherCalls();
    }
}
