using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Questions;

/// <summary><c>GET /api/courses/{courseId}/questions/{questionId}/messages</c> (029 US1).</summary>
public sealed class GetQuestionMessagesEndpoint(ISender sender)
    : Endpoint<GetQuestionMessagesRequest, GetQuestionMessagesResponse>
{
    public override void Configure()
    {
        Get("/api/courses/{CourseId:guid}/questions/{QuestionId:guid}/messages");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(GetQuestionMessagesRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetQuestionMessagesQuery(Route<Guid>("CourseId"), Route<Guid>("QuestionId"), req.Before),
            ct);

        switch (result.Error)
        {
            case null:
                var conversation = result.Conversation!;
                await Send.OkAsync(
                    new GetQuestionMessagesResponse(
                        QuestionResponse.From(conversation.Question),
                        conversation.Messages.Select(QuestionMessageResponse.From).ToList(),
                        conversation.HasEarlier),
                    ct);
                return;
            case GetQuestionMessagesError.NotFound:
                await QuestionProblems.NotFoundAsync(HttpContext, ct);
                return;
            case GetQuestionMessagesError.InvalidBefore:
                await QuestionProblems.SendAsync(
                    HttpContext,
                    StatusCodes.Status400BadRequest,
                    "InvalidBefore",
                    "Invalid message.",
                    "The message isn't part of this question.",
                    ct);
                return;
            default:
                throw new InvalidOperationException($"Unexpected get question messages error: {result.Error}");
        }
    }
}
