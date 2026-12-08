using System.Security.Claims;
using System.Text.Json;
using EducationPlatform.Api.Endpoints.Identity;
using EducationPlatform.Api.Endpoints.Identity.DTO;
using EducationPlatform.Application.Identity;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Commands.GoogleSignIn;
using EducationPlatform.Application.Identity.UseCases.Queries.GetExternalProviders;
using EducationPlatform.UnitTests.Application.Identity;
using FastEndpoints;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Identity;

// 023 contracts/google-sign-in-api.md.
public sealed class GoogleSignInEndpointsTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Mock<ISender> sender = new();
    private readonly Mock<IExternalSignInProviders> providers = new();
    private readonly Mock<IAuthenticationService> authentication = new();

    public GoogleSignInEndpointsTests() => Configured(true);

    [Fact]
    public async Task Providers_ReturnsTheConfiguredList()
    {
        sender.Setup(x => x.Send(It.IsAny<GetExternalProvidersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetExternalProvidersResult([ExternalLoginProviders.Google]));
        var endpoint = Create<GetExternalProvidersEndpoint>(sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        var response = JsonSerializer.Deserialize<ExternalProvidersResponse>(
            await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext),
            Json)!;
        Assert.Equal(["Google"], response.Providers);
    }

    [Fact]
    public async Task Start_NotConfigured_RedirectsWithUnavailable()
    {
        Configured(false);
        var endpoint = Create<GoogleSignInStartEndpoint>(providers.Object);

        await endpoint.HandleAsync(new GoogleSignInStartRequest { From = "register" }, CancellationToken.None);

        AssertRedirect(endpoint.HttpContext, "/register?google=unavailable");
        authentication.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Start_ChallengesGoogleWithTheCheckedValues()
    {
        AuthenticationProperties? sent = null;
        authentication.Setup(x => x.ChallengeAsync(
                It.IsAny<HttpContext>(), GoogleDefaults.AuthenticationScheme, It.IsAny<AuthenticationProperties>()))
            .Callback<HttpContext, string?, AuthenticationProperties?>((_, _, properties) => sent = properties)
            .Returns(Task.CompletedTask);
        var endpoint = Create<GoogleSignInStartEndpoint>(providers.Object);

        await endpoint.HandleAsync(
            new GoogleSignInStartRequest { From = "register", ReturnTo = "//evil.example", Language = "ru" },
            CancellationToken.None);

        Assert.NotNull(sent);
        Assert.Equal("/api/identity/google/complete", sent.RedirectUri);
        Assert.Equal("register", sent.Items[GoogleSignInRedirects.FromKey]);
        Assert.Equal("/", sent.Items[GoogleSignInRedirects.ReturnToKey]);
        Assert.Equal("ru", sent.Items[GoogleSignInRedirects.LanguageKey]);

        // The challenge writes Google's redirect without starting the response; FastEndpoints would
        // otherwise replace it with 204 No Content and the browser would never leave the page.
        Assert.True(endpoint.HttpContext.ResponseStarted());
    }

    [Fact]
    public async Task Complete_NotConfigured_RedirectsWithUnavailableWithoutAuthenticating()
    {
        Configured(false);
        var endpoint = CreateComplete();

        await endpoint.HandleAsync(CancellationToken.None);

        AssertRedirect(endpoint.HttpContext, "/login?google=unavailable");
        authentication.VerifyNoOtherCalls();
    }

    // Spec edge case "Interrupted or replayed return".
    [Fact]
    public async Task Complete_NoExternalCookie_RedirectsWithCancelled()
    {
        authentication.Setup(x => x.AuthenticateAsync(It.IsAny<HttpContext>(), IdentityConstants.ExternalScheme))
            .ReturnsAsync(AuthenticateResult.NoResult());
        var endpoint = CreateComplete();

        await endpoint.HandleAsync(CancellationToken.None);

        AssertRedirect(endpoint.HttpContext, "/login?google=cancelled");
        AssertExternalCookieDeleted();
        sender.VerifyNoOtherCalls();
    }

    // FR-008: the refresh cookie as for a password sign-in; no token in the address.
    [Fact]
    public async Task Complete_Success_SetsTheRefreshCookieAndOpensTheCompletionPage()
    {
        GoogleSignedIn(verified: "True", language: "ro");
        GoogleSignInCommand? command = null;
        sender.Setup(x => x.Send(It.IsAny<GoogleSignInCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<GoogleSignInResult>, CancellationToken>((request, _) => command = (GoogleSignInCommand)request)
            .ReturnsAsync(GoogleSignInResult.Success(IdentityTestData.Tokens, GoogleSignInOutcome.Created));
        var endpoint = CreateComplete();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(new GoogleSignInCommand("sub-1", "person@example.com", true, "Ana", "ro"), command);
        AssertRedirect(endpoint.HttpContext, "/auth/google/complete?returnTo=%2Fcourses%2F1");
        Assert.DoesNotContain("token", endpoint.HttpContext.Response.Headers.Location.ToString(), StringComparison.OrdinalIgnoreCase);
        var cookie = Assert.Single(endpoint.HttpContext.Response.Headers.SetCookie)!;
        Assert.StartsWith("ep_refresh_token=refresh-token;", cookie);
        AssertExternalCookieDeleted();
    }

    [Theory]
    [InlineData(GoogleSignInError.EmailNotVerified, "/register?google=unverified")]
    [InlineData(GoogleSignInError.AccountDeactivated, "/register?google=deactivated")]
    [InlineData(GoogleSignInError.AlreadyConnected, "/register?google=conflict")]
    public async Task Complete_Refusal_ReturnsToTheStartingPageWithItsCode(GoogleSignInError error, string location)
    {
        GoogleSignedIn();
        sender.Setup(x => x.Send(It.IsAny<GoogleSignInCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GoogleSignInResult.Failure(error));
        var endpoint = CreateComplete();

        await endpoint.HandleAsync(CancellationToken.None);

        AssertRedirect(endpoint.HttpContext, location);
        Assert.DoesNotContain(endpoint.HttpContext.Response.Headers.SetCookie, c => c!.StartsWith("ep_refresh_token", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("yes")]
    public async Task Complete_MissingOrUnreadableVerifiedFlag_IsNotVerified(string? verified)
    {
        GoogleSignedIn(verified: verified);
        GoogleSignInCommand? command = null;
        sender.Setup(x => x.Send(It.IsAny<GoogleSignInCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<GoogleSignInResult>, CancellationToken>((request, _) => command = (GoogleSignInCommand)request)
            .ReturnsAsync(GoogleSignInResult.Failure(GoogleSignInError.EmailNotVerified));

        await CreateComplete().HandleAsync(CancellationToken.None);

        Assert.False(command!.EmailVerified);
    }

    // Spec US1 scenario 3: no e-mail address shared reads as cancelled.
    [Fact]
    public async Task Complete_NoEmail_RedirectsWithCancelled()
    {
        GoogleSignedIn(email: null);
        var endpoint = CreateComplete();

        await endpoint.HandleAsync(CancellationToken.None);

        AssertRedirect(endpoint.HttpContext, "/register?google=cancelled");
        sender.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Complete_ValidationFailure_RedirectsWithCancelled()
    {
        GoogleSignedIn();
        sender.Setup(x => x.Send(It.IsAny<GoogleSignInCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException([new ValidationFailure("Email", "bad")]));
        var endpoint = CreateComplete();

        await endpoint.HandleAsync(CancellationToken.None);

        AssertRedirect(endpoint.HttpContext, "/register?google=cancelled");
    }

    private void Configured(bool configured) =>
        providers.Setup(x => x.IsConfigured(ExternalLoginProviders.Google)).Returns(configured);

    private void GoogleSignedIn(
        string? email = "person@example.com",
        string? verified = "true",
        string? language = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, "sub-1"), new(ClaimTypes.Name, "Ana") };
        if (email is not null)
        {
            claims.Add(new Claim(ClaimTypes.Email, email));
        }

        if (verified is not null)
        {
            claims.Add(new Claim(GoogleSignInCompleteEndpoint.EmailVerifiedClaim, verified));
        }

        var properties = new AuthenticationProperties();
        properties.Items[GoogleSignInRedirects.FromKey] = "register";
        properties.Items[GoogleSignInRedirects.ReturnToKey] = "/courses/1";
        properties.Items[GoogleSignInRedirects.LanguageKey] = language;

        var ticket = new AuthenticationTicket(
            new ClaimsPrincipal(new ClaimsIdentity(claims, "Google")),
            properties,
            IdentityConstants.ExternalScheme);

        authentication.Setup(x => x.AuthenticateAsync(It.IsAny<HttpContext>(), IdentityConstants.ExternalScheme))
            .ReturnsAsync(AuthenticateResult.Success(ticket));
    }

    private void AssertExternalCookieDeleted() =>
        authentication.Verify(
            x => x.SignOutAsync(It.IsAny<HttpContext>(), IdentityConstants.ExternalScheme, It.IsAny<AuthenticationProperties?>()),
            Times.Once);

    private static void AssertRedirect(HttpContext httpContext, string location)
    {
        Assert.Equal(StatusCodes.Status302Found, httpContext.Response.StatusCode);
        Assert.Equal(location, httpContext.Response.Headers.Location.ToString());
    }

    private GoogleSignInCompleteEndpoint CreateComplete() =>
        Create<GoogleSignInCompleteEndpoint>(sender.Object, providers.Object);

    private TEndpoint Create<TEndpoint>(params object[] dependencies)
        where TEndpoint : class, IEndpoint
    {
        var services = new ServiceCollection()
            .AddSingleton(authentication.Object)
            .AddLogging()
            .BuildServiceProvider();

        var endpoint = Factory.Create<TEndpoint>(
            context => context.RequestServices = services,
            dependencies);
        ((BaseEndpoint)(object)endpoint).HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }
}
