using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary><c>PUT /api/courses/{courseId}/questions/{questionId}/replies/{messageId}</c> (029 US6).</summary>
public sealed class CorrectReplyEndpoint(ISender sender) : Endpoint<QuestionTextRequest, QuestionMessageResponse>
{
    public override void Configure()
    {
        Put("/api/courses/{CourseId:guid}/questions/{QuestionId:guid}/replies/{MessageId:guid}");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(QuestionTextRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new CorrectReplyCommand(
                Route<Guid>("CourseId"),
                Route<Guid>("QuestionId"),
                Route<Guid>("MessageId"),
                req.Text ?? string.Empty),
            ct);

        switch (result.Error)
        {
            case null:
                await Send.OkAsync(QuestionMessageResponse.From(result.Message!), ct);
                return;
            case CorrectReplyError.NotFound:
                await QuestionProblems.NotFoundAsync(HttpContext, ct);
                return;
            case CorrectReplyError.NotYourReply:
                await QuestionProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status403Forbidden,
                    "NotYourReply",
                    "Not your reply.",
                    "Only the teacher who wrote a reply can correct it.",
                    ct);
                return;
            case CorrectReplyError.CourseArchived:
                await QuestionProblems.CourseArchivedAsync(HttpContext, ct);
                return;
            case CorrectReplyError.StudentNotEnrolled:
                await QuestionProblems.StudentNotEnrolledAsync(HttpContext, ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected correct reply error: {result.Error}");
        }
    }
}
