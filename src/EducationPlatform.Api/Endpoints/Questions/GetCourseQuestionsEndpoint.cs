using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary><c>GET /api/courses/{courseId}/questions</c> (029 US1).</summary>
public sealed class GetCourseQuestionsEndpoint(ISender sender)
    : Endpoint<GetCourseQuestionsRequest, GetCourseQuestionsResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{CourseId:guid}/questions");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(GetCourseQuestionsRequest req, CancellationToken ct)
    {
        var status = ParseStatus(req.Status);
        if (ValidationFailed)
        {
            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        var result = await sender.Send(
            new GetCourseQuestionsQuery(Route<Guid>("CourseId"), status, req.PageNumber, req.PageSize),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.OkAsync(
                    new GetCourseQuestionsResponse(
                        result.Items.Select(QuestionResponse.From).ToList(),
                        result.TotalCount,
                        req.PageNumber,
                        req.PageSize,
                        (int)Math.Ceiling(result.TotalCount / (double)req.PageSize),
                        result.WaitingCount),
                    ct);
                return;
            case GetCourseQuestionsError.NotFound:
                await QuestionProblems.NotFoundAsync(HttpContext, ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected get questions error: {result.Error}");
        }
    }

    /// <summary>A status name, case ignored. Numbers and unknown names are validation errors.</summary>
    private QuestionStatus? ParseStatus(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var name = value.Trim();
        if (Enum.GetNames<QuestionStatus>().Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return Enum.Parse<QuestionStatus>(name, ignoreCase: true);
        }

        AddError(r => r.Status!, $"'{value}' is not a question status.");
        return null;
    }
}
