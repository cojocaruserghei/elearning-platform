using EducationPlatform.Api.Services;
using EducationPlatform.Application.Notifications.UseCases.Commands.Unsubscribe;
using FastEndpoints;
using MediatR;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.Api.Endpoints.Notifications;

/// <summary>
/// 011 US4: one-click unsubscribe, anonymous (FR-006, research R10). Mail clients POST the form body
/// <c>List-Unsubscribe=One-Click</c> (RFC 8058); the frontend page posts an empty body. The body is
/// never read. 204 for any valid token; one 400 problem for every invalid one. The token isn't logged.
/// </summary>
public sealed class UnsubscribeEndpoint(ISender sender) : EndpointWithoutRequest
{
    public const string InvalidLinkTitle = "Invalid unsubscribe link";

    public override void Configure()
    {
        Post("/api/notifications/unsubscribe");
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(UnsubscribeRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var token = Query<string>("token", isRequired: false);
        var result = await sender.Send(new UnsubscribeCommand(token), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case UnsubscribeError.InvalidToken:
                    HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await HttpContext.Response.WriteAsJsonAsync(
                        new ProblemDetails
                        {
                            Status = StatusCodes.Status400BadRequest,
                            Title = InvalidLinkTitle,
                            Detail = "This unsubscribe link isn't valid. Change email notifications in Settings instead."
                        },
                        options: null,
                        contentType: "application/problem+json",
                        cancellationToken: ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected unsubscribe error: {result.Error}");
            }
        }

        await Send.NoContentAsync(ct);
    }
}
