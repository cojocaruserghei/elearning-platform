using EducationPlatform.Api.Endpoints.Faq.DTO;
using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Courses.Faq;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Faq;

/// <summary><c>POST /api/courses/{courseId}/faq</c> (spec 012 US4).</summary>
public sealed class AddFaqItemEndpoint(ISender sender) : Endpoint<FaqItemRequest, FaqItemResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/faq");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(FaqItemRequest req, CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");
        var result = await sender.Send(
            new AddFaqItemCommand(courseId, req.Question ?? string.Empty, req.Answer ?? string.Empty),
            ct);

        switch (result.Error)
        {
            case null:
                var item = result.Item!;
                HttpContext.Response.Headers.Location = $"/api/courses/{courseId}/faq/{item.Id}";
                await Send.ResponseAsync(FaqItemResponse.From(item), StatusCodes.Status201Created, ct);
                return;
            case AddFaqItemError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;
            case AddFaqItemError.Forbidden:
                await CourseContentProblems.ForbiddenAsync(HttpContext, ct);
                return;
            case AddFaqItemError.CourseArchived:
                await CourseContentProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            case AddFaqItemError.FaqLimitReached:
                await CourseContentProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status409Conflict,
                    "FaqLimitReached",
                    "FAQ is full.",
                    $"A course can have at most {FaqLimits.MaxItemsPerCourse} FAQ entries.",
                    ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected add FAQ error: {result.Error}");
        }
    }
}
