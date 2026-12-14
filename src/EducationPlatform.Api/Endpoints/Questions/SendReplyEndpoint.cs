using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary><c>POST /api/courses/{courseId}/questions/{questionId}/replies</c> (029 US1).</summary>
public sealed class SendReplyEndpoint(ISender sender) : Endpoint<QuestionTextRequest, QuestionMessageSentResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/questions/{QuestionId:guid}/replies");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(QuestionTextRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new SendReplyCommand(Route<Guid>("CourseId"), Route<Guid>("QuestionId"), req.Text ?? string.Empty),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.ResponseAsync(
                    new QuestionMessageSentResponse(
                        QuestionResponse.From(result.Question!),
                        QuestionMessageResponse.From(result.Message!)),
                    StatusCodes.Status201Created,
                    ct);
                return;
            case SendReplyError.NotFound:
                await QuestionProblems.NotFoundAsync(HttpContext, ct);
                return;
            case SendReplyError.CourseArchived:
                await QuestionProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            case SendReplyError.StudentNotEnrolled:
                await QuestionProblems.StudentNotEnrolledAsync(HttpContext, ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected send reply error: {result.Error}");
        }
    }
}
