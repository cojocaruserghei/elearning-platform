using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary><c>POST /api/courses/{courseId}/questions/{questionId}/follow-ups</c> (029 US4).</summary>
public sealed class SendFollowUpEndpoint(ISender sender) : Endpoint<QuestionTextRequest, QuestionMessageSentResponse>
{
    public override void Configure()
    {
        Post("/api/courses/{CourseId:guid}/questions/{QuestionId:guid}/follow-ups");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(QuestionTextRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new SendFollowUpCommand(Route<Guid>("CourseId"), Route<Guid>("QuestionId"), req.Text ?? string.Empty),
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
            case SendFollowUpError.NotFound:
                await QuestionProblems.NotFoundAsync(HttpContext, ct);
                return;
            case SendFollowUpError.CourseNotPublished:
                await QuestionProblems.CourseNotPublishedAsync(HttpContext, ct);
                return;
            case SendFollowUpError.TooManyInRow:
                await QuestionProblems.ConflictAsync(
                    HttpContext,
                    "TooManyInRow",
                    "Too many messages in a row.",
                    $"At most {CourseQuestion.MaxStudentMessagesInRow} messages can be sent before the teacher replies.",
                    ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected send follow-up error: {result.Error}");
        }
    }
}
