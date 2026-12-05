using EducationPlatform.Api.Endpoints.Dev.DTO;
using EducationPlatform.Application.Common.Email.UseCases.Commands.QueueTestEmail;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Dev;

/// <summary>
/// Development only (spec 009 research R11): queues the test email. Program.cs leaves this type out of
/// endpoint discovery in every other environment, so the route doesn't exist there (404).
/// </summary>
public sealed class QueueTestEmailEndpoint(ISender sender)
    : Endpoint<QueueTestEmailRequest, QueueTestEmailResponse>
{
    public override void Configure()
    {
        Post("/api/dev/test-email");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(QueueTestEmailRequest req, CancellationToken ct)
    {
        var result = await sender.Send(new QueueTestEmailCommand(req.To, req.Language), ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case QueueTestEmailError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected test email error: {result.Error}");
            }
        }

        await Send.ResponseAsync(new QueueTestEmailResponse(result.EmailId!.Value), StatusCodes.Status202Accepted, ct);
    }
}
