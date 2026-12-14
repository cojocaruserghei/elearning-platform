using EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary><c>DELETE /api/courses/{courseId}/questions/{questionId}</c> (029 US6).</summary>
public sealed class DeleteQuestionEndpoint(ISender sender) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/courses/{CourseId:guid}/questions/{QuestionId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(
            new DeleteQuestionCommand(Route<Guid>("CourseId"), Route<Guid>("QuestionId")),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.NoContentAsync(ct);
                return;
            case DeleteQuestionError.NotFound:
                await QuestionProblems.NotFoundAsync(HttpContext, ct);
                return;
            case DeleteQuestionError.CourseArchived:
                await QuestionProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            case DeleteQuestionError.HasReply:
                await QuestionProblems.ConflictAsync(
                    HttpContext,
                    "HasReply",
                    "The question has a reply.",
                    "A question with a reply can't be deleted. It can be marked resolved.",
                    ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected delete question error: {result.Error}");
        }
    }
}
