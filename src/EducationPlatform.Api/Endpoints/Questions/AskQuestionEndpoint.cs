using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary><c>POST /api/courses/{courseId}/questions</c> (029 US1, US3).</summary>
public sealed class AskQuestionEndpoint(ISender sender) : Endpoint<AskQuestionRequest, QuestionResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/questions");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(AskQuestionRequest req, CancellationToken ct)
    {
        var courseId = Route<Guid>("CourseId");
        var source = ParseSource(req.Source);
        if (ValidationFailed)
        {
            await Send.ErrorsAsync(cancellation: ct);
            return;
        }

        var result = await sender.Send(new AskQuestionCommand(courseId, req.Text ?? string.Empty, source), ct);

        switch (result.Error)
        {
            case null:
                var response = QuestionResponse.From(result.Question!);
                HttpContext.Response.Headers.Location = $"/api/courses/{courseId}/questions/{response.Id}/messages";
                await Send.ResponseAsync(response, StatusCodes.Status201Created, ct);
                return;
            case AskQuestionError.NotFound:
                await QuestionProblems.NotFoundAsync(HttpContext, ct);
                return;
            case AskQuestionError.NotEnrolled:
                await QuestionProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status403Forbidden,
                    "NotEnrolled",
                    "Not enrolled.",
                    "Only students enrolled in the course can ask its teacher.",
                    ct);
                return;
            case AskQuestionError.CourseNotPublished:
                await QuestionProblems.CourseNotPublishedAsync(HttpContext, ct);
                return;
            case AskQuestionError.InvalidSource:
                await QuestionProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status400BadRequest,
                    "InvalidSource",
                    "Invalid source.",
                    "The source is missing, belongs to another course, or can't be opened.",
                    ct);
                return;
            case AskQuestionError.InvalidSourceTime:
                await QuestionProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status400BadRequest,
                    "InvalidSourceTime",
                    "Invalid time.",
                    "The time is after the end of the recording.",
                    ct);
                return;
            case AskQuestionError.TooManyWaiting:
                await QuestionProblems.ConflictAsync(
                    HttpContext,
                    "TooManyWaiting",
                    "Too many waiting questions.",
                    $"At most {CourseQuestion.MaxWaitingPerStudent} of your questions in a course can wait for an answer.",
                    ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected ask question error: {result.Error}");
        }
    }

    /// <summary>The kind by its name, case ignored. Numbers and unknown names are validation errors.</summary>
    private QuestionSourceChoice? ParseSource(AskQuestionSourceRequest? source)
    {
        if (source is null)
        {
            return null;
        }

        var name = source.Kind?.Trim();
        if (Enum.GetNames<QuestionSourceKind>().Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return new QuestionSourceChoice(
                Enum.Parse<QuestionSourceKind>(name!, ignoreCase: true),
                source.ItemId,
                source.TimeSeconds);
        }

        AddError(r => r.Source!.Kind!, "The kind of source is missing or unknown.");
        return null;
    }
}
