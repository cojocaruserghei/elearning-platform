using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Api.Endpoints.Recordings.DTO;
using EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingChat;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Recordings;

/// <summary><c>GET /api/recordings/{recordingId}/chat</c>: the session chat for replay (research R9).</summary>
public sealed class GetRecordingChatEndpoint(ISender sender) : EndpointWithoutRequest<RecordingChatResponse>
{
    public override void Configure()
    {
        Get("/api/recordings/{RecordingId:guid}/chat");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetRecordingChatQuery(Route<Guid>("RecordingId")), ct);

        switch (result.Error)
        {
            case null:
                await Send.OkAsync(
                    new RecordingChatResponse(
                        result.StartedAt,
                        [
                            .. result.Messages.Select(message => new RecordingChatMessageResponse(
                                message.Id,
                                message.SenderDisplayName,
                                message.Content,
                                message.SentAt,
                                message.OffsetMs))
                        ]),
                    ct);
                return;

            case GetRecordingChatError.NotFound:
                await CourseContentProblems.NotFoundAsync(HttpContext, ct);
                return;

            default:
                throw new InvalidOperationException($"Unexpected recording chat error: {result.Error}");
        }
    }
}
