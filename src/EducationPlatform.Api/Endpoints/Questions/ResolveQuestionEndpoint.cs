using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary><c>POST /api/courses/{courseId}/questions/{questionId}/resolve</c> (029 US4).</summary>
public sealed class ResolveQuestionEndpoint(ISender sender) : Endpoint<ResolveQuestionRequest, QuestionResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/questions/{QuestionId:guid}/resolve");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(ResolveQuestionRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new ResolveQuestionCommand(Route<Guid>("CourseId"), Route<Guid>("QuestionId"), req.LastMessageId),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.OkAsync(QuestionResponse.From(result.Question!), ct);
                return;
            case ResolveQuestionError.NotFound:
                await QuestionProblems.NotFoundAsync(HttpContext, ct);
                return;
            case ResolveQuestionError.CourseArchived:
                await QuestionProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            case ResolveQuestionError.StudentNotEnrolled:
                await QuestionProblems.StudentNotEnrolledAsync(HttpContext, ct);
                return;
            case ResolveQuestionError.NewMessage:
                await QuestionProblems.ConflictAsync(
                    HttpContext,
                    "NewMessage",
                    "There is a new message.",
                    "Read the new message before marking the question resolved.",
                    ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected resolve question error: {result.Error}");
        }
    }
}
