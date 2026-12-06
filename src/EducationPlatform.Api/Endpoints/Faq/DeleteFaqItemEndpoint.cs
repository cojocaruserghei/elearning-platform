using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.DeleteFaqItem;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Faq;

/// <summary><c>DELETE /api/courses/{courseId}/faq/{itemId}</c> (spec 012 US4).</summary>
public sealed class DeleteFaqItemEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/courses/{CourseId:guid}/faq/{ItemId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new DeleteFaqItemCommand(Route<Guid>("CourseId"), Route<Guid>("ItemId")),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;
            case DeleteFaqItemError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;
            case DeleteFaqItemError.Forbidden:
                await CourseContentProblems.ForbiddenAsync(HttpContext, ct);
                return;
            case DeleteFaqItemError.CourseArchived:
                await CourseContentProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected delete FAQ error: {result.Error}");
        }
    }
}
