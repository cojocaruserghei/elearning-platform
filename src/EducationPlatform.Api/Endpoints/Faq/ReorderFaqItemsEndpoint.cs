using EducationPlatform.Api.Endpoints.Faq.DTO;
using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.ReorderFaqItems;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Faq;

/// <summary>
/// <c>PUT /api/courses/{courseId}/faq/order</c> (spec 012 US4). <c>order</c> is a literal segment; the
/// item routes are constrained to <c>guid</c>, so they never match it.
/// </summary>
public sealed class ReorderFaqItemsEndpoint(ISender sender) : Endpoint<ReorderFaqItemsRequest>
{
    public override void Configure()
    {
        Put("/api/courses/{CourseId:guid}/faq/order");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(ReorderFaqItemsRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new ReorderFaqItemsCommand(Route<Guid>("CourseId"), req.ItemIds ?? []),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;
            case ReorderFaqItemsError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;
            case ReorderFaqItemsError.Forbidden:
                await CourseContentProblems.ForbiddenAsync(HttpContext, ct);
                return;
            case ReorderFaqItemsError.CourseArchived:
                await CourseContentProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            case ReorderFaqItemsError.OrderMismatch:
                await CourseContentProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status400BadRequest,
                    "OrderMismatch",
                    "Order does not match.",
                    "Send every FAQ entry of the course exactly once.",
                    ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected reorder FAQ error: {result.Error}");
        }
    }
}
