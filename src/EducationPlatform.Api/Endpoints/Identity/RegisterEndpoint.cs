using EducationPlatform.Api.Endpoints.Identity.DTO;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Identity.UseCases.Commands.Register;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Identity;

/// <summary>005 FR-001a: registration logs the user in, with the same result as login.</summary>
public sealed class RegisterEndpoint(ISender sender) : Endpoint<RegisterRequest>
{
    public override void Configure()
    {
        Post("/api/identity/register");
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(IdentityRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(RegisterRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new RegisterCommand(req.Email, req.Password, req.DisplayName, req.PreferredLanguage),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case RegisterError.EmailAlreadyRegistered:
                    await IdentityProblems.SendEmailAlreadyRegisteredAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected register error: {result.Error}");
            }
        }

        await Send.OkAsync(RefreshTokenCookie.Issue(HttpContext.Response, result.Tokens!), ct);
    }
}
