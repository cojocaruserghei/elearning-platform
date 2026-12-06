using EducationPlatform.Api.Endpoints.Faq.DTO;
using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Application.Courses.Faq.UseCases.Queries.GetCourseFaq;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Faq;

/// <summary><c>GET /api/courses/{courseId}/faq</c> (spec 012 US4).</summary>
public sealed class GetCourseFaqEndpoint(ISender sender) : EndpointWithoutRequest<GetCourseFaqResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{CourseId:guid}/faq");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetCourseFaqQuery(Route<Guid>("CourseId")), ct);
        if (!result.Succeeded)
        {
            await CourseContentProblems.NotFoundAsync(HttpContext, ct);
            return;
        }

        await Send.OkAsync(new GetCourseFaqResponse(result.Items.Select(FaqItemResponse.From).ToList()), ct);
    }
}
