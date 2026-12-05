using EducationPlatform.Api.Endpoints.Identity.DTO;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Identity.UseCases.Commands.Login;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Identity;

public sealed class LoginEndpoint(ISender sender) : Endpoint<LoginRequest>
{
    public override void Configure()
    {
        Post("/api/identity/login");
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(IdentityRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(LoginRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new LoginCommand(req.Email, req.Password), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case LoginError.InvalidCredentials:
                    await IdentityProblems.SendInvalidCredentialsAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected login error: {result.Error}");
            }
        }

        await Send.OkAsync(RefreshTokenCookie.Issue(HttpContext.Response, result.Tokens!), ct);
    }
}
