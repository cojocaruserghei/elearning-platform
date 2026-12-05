using EducationPlatform.Api.Endpoints.CourseInvitations.DTO;
using EducationPlatform.Api.Services;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetInvitationPreview;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.CourseInvitations;

/// <summary>Spec 008 User Story 2: anyone holding an invitation link sees which course it is for.</summary>
public sealed class GetInvitationPreviewEndpoint(ISender sender)
    : Endpoint<GetInvitationPreviewRequest, InvitationPreviewResponse>
{
    public override void Configure()
    {
        Get("/api/invitations/{token}");

        // Research R10: the link is opened before signing in.
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(InvitationRateLimiting.PolicyName));
    }

    public override async Task HandleAsync(GetInvitationPreviewRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new GetInvitationPreviewQuery(request.Token), ct);

        if (result.Succeeded)
        {
            await Send.OkAsync(InvitationPreviewResponse.From(result.Preview!), ct);
            return;
        }

        switch (result.Error)
        {
            // Unknown and malformed tokens look the same.
            case GetInvitationPreviewError.NotFound:
                await Send.NotFoundAsync(ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected invitation preview error: {result.Error}.");
        }
    }
}
