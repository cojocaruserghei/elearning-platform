using EducationPlatform.Api.Endpoints.Profiles.DTO;
using EducationPlatform.Api.Endpoints.Identity;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Profiles;

/// <summary>
/// <c>POST /api/me/password</c> (014 US1 AC5, research R7). Sets a new refresh cookie for this session;
/// every other session ends at its next refresh. The body is never logged.
/// </summary>
public sealed class ChangeMyPasswordEndpoint(ISender sender) : Endpoint<ChangeMyPasswordRequest>
{
    public override void Configure()
    {
        Post("/api/me/password");
        Policies("AuthenticatedUser");
        Options(builder => builder.RequireRateLimiting(IdentityRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(ChangeMyPasswordRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new ChangeMyPasswordCommand(req.CurrentPassword, req.NewPassword), ct);

        switch (result.Error)
        {
            case null:
                RefreshTokenCookie.Issue(HttpContext.Response, result.Tokens!);
                await Send.NoContentAsync(ct);
                return;

            case ChangeMyPasswordError.WrongPassword:
                await ProfileProblems.FieldErrorsAsync(
                    HttpContext,
                    "currentPassword",
                    ["The current password is wrong."],
                    nameof(ChangeMyPasswordError.WrongPassword),
                    ct);
                return;

            case ChangeMyPasswordError.Rejected:
                await ProfileProblems.FieldErrorsAsync(
                    HttpContext,
                    "newPassword",
                    result.Messages,
                    nameof(ChangeMyPasswordError.Rejected),
                    ct);
                return;

            case ChangeMyPasswordError.NotFound:
                await ProfileProblems.NotFoundAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected change password error: {result.Error}");
        }
    }
}
