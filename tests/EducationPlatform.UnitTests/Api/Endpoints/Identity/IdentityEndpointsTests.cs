using System.Text.Json;
using EducationPlatform.Api.Endpoints.Identity;
using EducationPlatform.Api.Endpoints.Identity.DTO;
using EducationPlatform.Application.Identity.UseCases.Commands.Login;
using EducationPlatform.Application.Identity.UseCases.Commands.Logout;
using EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;
using EducationPlatform.Application.Identity.UseCases.Commands.Register;
using EducationPlatform.UnitTests.Application.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Identity;

public sealed class IdentityEndpointsTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Mock<ISender> sender = new();

    // 005 FR-004, FR-006b: the access token in the body, the refresh token only in the cookie.
    [Fact]
    public async Task Login_Success_ReturnsAccessTokenAndSetsTheRefreshCookie()
    {
        sender.Setup(x => x.Send(new LoginCommand("user@example.com", "secret"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(LoginResult.Success(IdentityTestData.Tokens));
        var endpoint = Create<LoginEndpoint>();

        await endpoint.HandleAsync(new LoginRequest("user@example.com", "secret"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await ReadBodyAsync(endpoint.HttpContext);
        Assert.DoesNotContain("refresh", body, StringComparison.OrdinalIgnoreCase);
        var response = JsonSerializer.Deserialize<TokenResponse>(body, Json)!;
        Assert.Equal(new TokenResponse("Bearer", "access-token", 900), response);
        AssertRefreshCookieSet(endpoint.HttpContext, "refresh-token");
    }

    [Fact]
    public async Task Login_Failure_Returns401ProblemDetailsWithoutCookie()
    {
        sender.Setup(x => x.Send(It.IsAny<LoginCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(LoginResult.Failure(LoginError.InvalidCredentials));
        var endpoint = Create<LoginEndpoint>();

        await endpoint.HandleAsync(new LoginRequest("user@example.com", "wrong"), CancellationToken.None);

        var problem = await ReadProblemAsync(endpoint.HttpContext);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.Status);
        Assert.Equal("Invalid email or password.", problem.Title);
        Assert.Equal(0, endpoint.HttpContext.Response.Headers.SetCookie.Count);
    }

    // 005 FR-001a.
    [Fact]
    public async Task Register_Success_LogsTheUserIn()
    {
        sender.Setup(x => x.Send(It.IsAny<RegisterCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RegisterResult.Success(IdentityTestData.Tokens));
        var endpoint = Create<RegisterEndpoint>();

        await endpoint.HandleAsync(
            new RegisterRequest("new@example.com", "Password-1234", null),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        AssertRefreshCookieSet(endpoint.HttpContext, "refresh-token");
    }

    [Fact]
    public async Task Register_EmailTaken_Returns400WithAnEmailError()
    {
        sender.Setup(x => x.Send(It.IsAny<RegisterCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RegisterResult.Failure(RegisterError.EmailAlreadyRegistered));
        var endpoint = Create<RegisterEndpoint>();

        await endpoint.HandleAsync(
            new RegisterRequest("taken@example.com", "Password-1234", null),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        var problem = JsonSerializer.Deserialize<ValidationProblemDetails>(
            await ReadBodyAsync(endpoint.HttpContext),
            Json)!;
        Assert.Contains("email", problem.Errors.Keys);
    }

    [Fact]
    public async Task Refresh_SendsTheCookieTokenAndSetsANewCookie()
    {
        sender.Setup(x => x.Send(new RefreshTokensCommand("old-token"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RefreshTokensResult.Success(IdentityTestData.Tokens));
        var endpoint = Create<RefreshTokenEndpoint>();
        endpoint.HttpContext.Request.Headers.Cookie = "ep_refresh_token=old-token";

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        AssertRefreshCookieSet(endpoint.HttpContext, "refresh-token");
    }

    // 005 Gap 5: refresh failures are 401 ProblemDetails, and the dead cookie is cleared.
    [Fact]
    public async Task Refresh_Failure_Returns401ProblemDetailsAndClearsTheCookie()
    {
        sender.Setup(x => x.Send(new RefreshTokensCommand(null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RefreshTokensResult.Failure(RefreshTokensError.InvalidRefreshToken));
        var endpoint = Create<RefreshTokenEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        var problem = await ReadProblemAsync(endpoint.HttpContext);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.Status);
        AssertRefreshCookieCleared(endpoint.HttpContext);
    }

    [Fact]
    public async Task Logout_RevokesTheCookieTokenAndClearsTheCookie()
    {
        var endpoint = Create<LogoutEndpoint>();
        endpoint.HttpContext.Request.Headers.Cookie = "ep_refresh_token=current";

        await endpoint.HandleAsync(CancellationToken.None);

        sender.Verify(x => x.Send(new LogoutCommand("current"), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        AssertRefreshCookieCleared(endpoint.HttpContext);
    }

    private TEndpoint Create<TEndpoint>()
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender.Object);
        ((BaseEndpoint)(object)endpoint).HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static void AssertRefreshCookieSet(HttpContext httpContext, string value)
    {
        var cookie = Assert.Single(httpContext.Response.Headers.SetCookie)!;
        Assert.StartsWith($"ep_refresh_token={value};", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/identity", cookie, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertRefreshCookieCleared(HttpContext httpContext)
    {
        var cookie = Assert.Single(httpContext.Response.Headers.SetCookie)!;
        Assert.StartsWith("ep_refresh_token=;", cookie);
        Assert.Contains("expires=Thu, 01 Jan 1970", cookie, StringComparison.OrdinalIgnoreCase);
    }

    internal static async Task<string> ReadBodyAsync(HttpContext httpContext)
    {
        httpContext.Response.Body.Position = 0;
        using var reader = new StreamReader(httpContext.Response.Body, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }

    internal static async Task<ProblemDetails> ReadProblemAsync(HttpContext httpContext) =>
        JsonSerializer.Deserialize<ProblemDetails>(await ReadBodyAsync(httpContext), Json)!;
}
