using EducationPlatform.Application.Common.Email;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Emails;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;
using EducationPlatform.UnitTests.Application.CourseInvitations;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EducationPlatform.UnitTests.Application.Identity;

// 023 research R5: login first, then a verified e-mail match, then a new Student.
public sealed class GoogleSignInCommandHandlerTests
{
    private const string Google = ExternalLoginProviders.Google;
    private const string Key = "google-sub-1";

    private readonly Mock<IIdentityService> identity = new(MockBehavior.Strict);
    private readonly Mock<IAuthTokenService> tokens = new(MockBehavior.Strict);
    private readonly Mock<IEmailOutbox> outbox = new(MockBehavior.Strict);
    private readonly TestClock clock = new(new DateTimeOffset(2026, 12, 8, 9, 30, 0, TimeSpan.Zero));
    private readonly List<string> calls = [];

    // FR-005.
    [Fact]
    public async Task UnverifiedEmail_IsRefusedAndNothingIsReadOrWritten()
    {
        var result = await HandleAsync(Command(verified: false));

        Assert.False(result.Succeeded);
        Assert.Equal(GoogleSignInError.EmailNotVerified, result.Error);
        identity.VerifyNoOtherCalls();
        tokens.VerifyNoOtherCalls();
        outbox.VerifyNoOtherCalls();
    }

    // US1, FR-002, BR-001, data-model.md ApplicationUser.DisplayName, ApplicationUser.PreferredLanguage.
    [Fact]
    public async Task NewEmail_CreatesAStudentWithTheGoogleNameAndLanguage_WithoutAnEmail()
    {
        var userId = Guid.NewGuid();
        NoLogin();
        NoEmailMatch();
        identity.Setup(x => x.CreateStudentWithLoginAsync(
                "person@example.com", "Ana Popescu", "ro", Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        IssuesTokens(userId);

        var result = await HandleAsync(Command(email: " person@example.com ", name: " Ana Popescu ", language: "ro"));

        Assert.True(result.Succeeded);
        Assert.Equal(GoogleSignInOutcome.Created, result.Outcome);
        Assert.Same(IdentityTestData.Tokens, result.Tokens);
        outbox.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("  ", "de")]
    public async Task NewEmail_NoNameOrLanguage_UsesTheEmailAndEnglish(string? name, string? language)
    {
        var userId = Guid.NewGuid();
        NoLogin();
        NoEmailMatch();
        identity.Setup(x => x.CreateStudentWithLoginAsync(
                "person@example.com", "person@example.com", "en", Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        IssuesTokens(userId);

        var result = await HandleAsync(Command(name: name, language: language));

        Assert.Equal(GoogleSignInOutcome.Created, result.Outcome);
    }

    [Fact]
    public async Task NewEmail_LongName_IsCutToTheDisplayNameLimit()
    {
        var userId = Guid.NewGuid();
        NoLogin();
        NoEmailMatch();
        identity.Setup(x => x.CreateStudentWithLoginAsync(
                It.IsAny<string>(),
                It.Is<string>(name => name.Length == IdentityRules.MaxDisplayNameLength),
                It.IsAny<string>(), Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(userId);
        IssuesTokens(userId);

        var result = await HandleAsync(Command(name: new string('n', IdentityRules.MaxDisplayNameLength + 10)));

        Assert.True(result.Succeeded);
    }

    // Research R5 "Races": the create lost to another first sign-in; the second look finds its login.
    [Fact]
    public async Task CreateLosesARace_LooksAgainAndSignsIntoTheWinner()
    {
        var winner = Guid.NewGuid();
        identity.SetupSequence(x => x.FindByLoginAsync(Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExternalAccount?)null)
            .ReturnsAsync(Account(winner));
        NoEmailMatch();
        identity.Setup(x => x.CreateStudentWithLoginAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);
        IssuesTokens(winner);

        var result = await HandleAsync(Command());

        Assert.Equal(GoogleSignInOutcome.SignedIn, result.Outcome);
        tokens.Verify(x => x.IssueAsync(winner, It.IsAny<CancellationToken>()), Times.Once);
    }

    // US2, FR-003, FR-006: found by Google's id even when Google's address changed.
    [Fact]
    public async Task ConnectedLogin_SignsIn_EvenWithAnotherEmailAtGoogle()
    {
        var userId = Guid.NewGuid();
        identity.Setup(x => x.FindByLoginAsync(Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Account(userId, email: "old@example.com"));
        IssuesTokens(userId);

        var result = await HandleAsync(Command(email: "new-at-google@example.com"));

        Assert.True(result.Succeeded);
        Assert.Equal(GoogleSignInOutcome.SignedIn, result.Outcome);
        identity.Verify(x => x.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        outbox.VerifyNoOtherCalls();
    }

    // US2 scenario 2, FR-007, data-model.md ApplicationUser.IsActive.
    [Fact]
    public async Task ConnectedLogin_Deactivated_IsRefused()
    {
        identity.Setup(x => x.FindByLoginAsync(Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Account(Guid.NewGuid(), isActive: false));

        var result = await HandleAsync(Command());

        Assert.Equal(GoogleSignInError.AccountDeactivated, result.Error);
        tokens.VerifyNoOtherCalls();
    }

    // FR-007, BR-002: a deactivated account's address cannot make a new account either.
    [Fact]
    public async Task EmailMatch_Deactivated_IsRefusedAndNothingIsCreated()
    {
        NoLogin();
        identity.Setup(x => x.FindByEmailAsync("person@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Account(Guid.NewGuid(), isActive: false));

        var result = await HandleAsync(Command());

        Assert.Equal(GoogleSignInError.AccountDeactivated, result.Error);
        identity.Verify(x => x.CreateStudentWithLoginAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
        outbox.VerifyNoOtherCalls();
    }

    // Spec edge case "Too many attempts": the password lockout does not block Google sign-in. The
    // handler never asks about lockout; an active account found by login signs in.
    [Fact]
    public async Task ConnectedLogin_InPasswordLockout_StillSignsIn()
    {
        var userId = Guid.NewGuid();
        identity.Setup(x => x.FindByLoginAsync(Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Account(userId));
        IssuesTokens(userId);

        var result = await HandleAsync(Command());

        Assert.True(result.Succeeded);
        identity.Verify(x => x.CheckPasswordAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // US3, FR-004, FR-013: the e-mail is queued before the login is added, so one save stores both.
    [Fact]
    public async Task EmailMatch_ConnectsSendsOneWarningAndSignsIn()
    {
        var userId = Guid.NewGuid();
        NoLogin();
        identity.Setup(x => x.FindByEmailAsync("person@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Account(userId, displayName: "Teacher Tom", language: "ru"));
        identity.Setup(x => x.HasLoginAsync(userId, Google, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        GoogleAccountConnectedEmail? sent = null;
        EmailRecipient? recipient = null;
        EmailOptions? options = null;
        outbox.Setup(x => x.Enqueue(It.IsAny<GoogleAccountConnectedEmail>(), It.IsAny<EmailRecipient>(), It.IsAny<EmailOptions?>()))
            .Callback<GoogleAccountConnectedEmail, EmailRecipient, EmailOptions?>((message, to, emailOptions) =>
            {
                calls.Add("enqueue");
                sent = message;
                recipient = to;
                options = emailOptions;
            })
            .Returns(Guid.NewGuid());
        identity.Setup(x => x.AddLoginAsync(userId, Google, Key, It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("add-login"))
            .ReturnsAsync(ExternalLoginOutcome.Added);
        IssuesTokens(userId);

        var result = await HandleAsync(Command());

        Assert.True(result.Succeeded);
        Assert.Equal(GoogleSignInOutcome.Connected, result.Outcome);
        Assert.Equal(["enqueue", "add-login"], calls);
        Assert.Equal(new GoogleAccountConnectedEmail("Teacher Tom", "person@example.com", "2026-12-08 09:30"), sent);
        Assert.Equal(new EmailRecipient("person@example.com", "Teacher Tom"), recipient);
        Assert.Equal("ru", options?.Language);
        identity.Verify(x => x.CreateStudentWithLoginAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    // BR-004.
    [Fact]
    public async Task EmailMatch_AlreadyConnectedToAnotherGoogleAccount_IsRefusedAndNothingChanges()
    {
        var userId = Guid.NewGuid();
        NoLogin();
        identity.Setup(x => x.FindByEmailAsync("person@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Account(userId));
        identity.Setup(x => x.HasLoginAsync(userId, Google, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await HandleAsync(Command());

        Assert.Equal(GoogleSignInError.AlreadyConnected, result.Error);
        outbox.VerifyNoOtherCalls();
        tokens.VerifyNoOtherCalls();
        identity.Verify(x => x.AddLoginAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // SC-006: a later sign-in is found by its login and sends nothing.
    [Fact]
    public async Task LaterSignIn_AfterConnecting_SendsNoEmail()
    {
        var userId = Guid.NewGuid();
        identity.Setup(x => x.FindByLoginAsync(Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Account(userId));
        IssuesTokens(userId);

        await HandleAsync(Command());

        outbox.VerifyNoOtherCalls();
    }

    private Task<GoogleSignInResult> HandleAsync(GoogleSignInCommand command) =>
        new GoogleSignInCommandHandler(
                identity.Object,
                tokens.Object,
                outbox.Object,
                clock,
                NullLogger<GoogleSignInCommandHandler>.Instance)
            .Handle(command, CancellationToken.None);

    private void NoLogin() =>
        identity.Setup(x => x.FindByLoginAsync(Google, Key, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExternalAccount?)null);

    private void NoEmailMatch() =>
        identity.Setup(x => x.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExternalAccount?)null);

    private void IssuesTokens(Guid userId) =>
        tokens.Setup(x => x.IssueAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Tokens);

    private static ExternalAccount Account(
        Guid id,
        bool isActive = true,
        string email = "person@example.com",
        string displayName = "Person",
        string? language = null) =>
        new(id, email, displayName, isActive, language);

    private static GoogleSignInCommand Command(
        bool verified = true,
        string email = "person@example.com",
        string? name = "Person",
        string? language = null) =>
        new(Key, email, verified, name, language);
}
