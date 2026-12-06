using EducationPlatform.Api.Endpoints.Faq.DTO;
using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.UpdateFaqItem;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Faq;

/// <summary><c>PUT /api/courses/{courseId}/faq/{itemId}</c> (spec 012 US4).</summary>
public sealed class UpdateFaqItemEndpoint(ISender sender) : Endpoint<FaqItemRequest>
{
    public override void Configure()
    {
        Put("/api/courses/{CourseId:guid}/faq/{ItemId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(FaqItemRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new UpdateFaqItemCommand(
                Route<Guid>("CourseId"),
                Route<Guid>("ItemId"),
                req.Question ?? string.Empty,
                req.Answer ?? string.Empty),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;
            case UpdateFaqItemError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;
            case UpdateFaqItemError.Forbidden:
                await CourseContentProblems.ForbiddenAsync(HttpContext, ct);
                return;
            case UpdateFaqItemError.CourseArchived:
                await CourseContentProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected update FAQ error: {result.Error}");
        }
    }
}
