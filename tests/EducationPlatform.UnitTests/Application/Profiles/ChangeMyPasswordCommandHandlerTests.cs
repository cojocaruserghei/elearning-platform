using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;
using EducationPlatform.UnitTests.Application.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 US1 AC5, research R7.</summary>
public sealed class ChangeMyPasswordCommandHandlerTests
{
    private const string Current = "Current-Pass-1";
    private const string Next = "Brand-New-Pass-2";

    private readonly Guid userId = Guid.NewGuid();
    private readonly Mock<IIdentityService> identity = new(MockBehavior.Strict);
    private readonly Mock<IAuthTokenService> tokens = new(MockBehavior.Strict);

    [Fact]
    public async Task Changed_RevokesEveryToken_AndIssuesANewPair()
    {
        Outcome(PasswordChangeOutcome.Of(PasswordChangeStatus.Changed));
        var sequence = new MockSequence();
        tokens.InSequence(sequence).Setup(x => x.RevokeAllAsync(userId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        tokens.InSequence(sequence).Setup(x => x.IssueAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(IdentityTestData.Tokens);

        var result = await Handle();

        Assert.True(result.Succeeded);
        Assert.Same(IdentityTestData.Tokens, result.Tokens);
        tokens.Verify(x => x.RevokeAllAsync(userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(PasswordChangeStatus.WrongPassword, ChangeMyPasswordError.WrongPassword)]
    [InlineData(PasswordChangeStatus.NotFound, ChangeMyPasswordError.NotFound)]
    public async Task Failures_MapToTheirError_AndRevokeNothing(PasswordChangeStatus status, ChangeMyPasswordError error)
    {
        Outcome(PasswordChangeOutcome.Of(status));

        var result = await Handle();

        Assert.Equal(error, result.Error);
        Assert.Null(result.Tokens);
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Rejected_CarriesTheMessages()
    {
        Outcome(new PasswordChangeOutcome(PasswordChangeStatus.Rejected, ["Too common."]));

        var result = await Handle();

        Assert.Equal(ChangeMyPasswordError.Rejected, result.Error);
        Assert.Equal(["Too common."], result.Messages);
        tokens.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Anonymous_IsNotFound()
    {
        var result = await new ChangeMyPasswordCommandHandler(
                IdentityTestData.CurrentUser(null).Object,
                identity.Object,
                tokens.Object,
                NullLogger<ChangeMyPasswordCommandHandler>.Instance)
            .Handle(new ChangeMyPasswordCommand(Current, Next), CancellationToken.None);

        Assert.Equal(ChangeMyPasswordError.NotFound, result.Error);
    }

    [Fact]
    public void TheCommand_NeverPrintsThePasswords() =>
        Assert.DoesNotContain(Current, new ChangeMyPasswordCommand(Current, Next).ToString(), StringComparison.Ordinal);

    private void Outcome(PasswordChangeOutcome outcome) =>
        identity
            .Setup(x => x.ChangePasswordAsync(userId, Current, Next, It.IsAny<CancellationToken>()))
            .ReturnsAsync(outcome);

    private Task<ChangeMyPasswordResult> Handle() =>
        new ChangeMyPasswordCommandHandler(
                IdentityTestData.CurrentUser(userId, "Student").Object,
                identity.Object,
                tokens.Object,
                NullLogger<ChangeMyPasswordCommandHandler>.Instance)
            .Handle(new ChangeMyPasswordCommand(Current, Next), CancellationToken.None);
}
