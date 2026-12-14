using EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.LiveClassrooms;

/// <summary>004 FR-015: read-only chat history, also after the classroom closed.</summary>
public sealed class GetClassroomChatHistoryEndpoint(ISender sender)
    : Endpoint<GetClassroomChatHistoryRequest, GetClassroomChatHistoryResponse>
{
    public override void Configure()
    {
        Get("/api/classrooms/{ClassroomId:guid}/messages");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(GetClassroomChatHistoryRequest request, CancellationToken ct)
    {
        var result = await sender.Send(
            new GetClassroomChatHistoryQuery(
                request.ClassroomId,
                request.PageNumber,
                request.PageSize,
                request.MessageId),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case GetClassroomChatHistoryError.Forbidden:
                    await ClassroomProblems.SendForbiddenAsync(HttpContext, ct);
                    return;

                case GetClassroomChatHistoryError.NotFound:
                    await ClassroomProblems.SendNotFoundAsync(HttpContext, ct);
                    return;

                default:
                    throw new InvalidOperationException(
                        $"Unexpected chat history error: {result.Error}");
            }
        }

        await Send.OkAsync(
            new GetClassroomChatHistoryResponse(
                result.Items!
                    .Select(message => new ClassroomChatMessageResponse(
                        message.Id,
                        message.SenderId,
                        message.SenderDisplayName,
                        message.Content,
                        message.SentAt,
                        message.SharedMaterial is { } card
                            ? new SharedMaterialCardResponse(card.Id, card.FileName, card.ContentType, card.SizeBytes, card.ScanStatus)
                            : null))
                    .ToList(),
                result.TotalCount,
                result.PageNumber,
                result.PageSize,
                result.TotalPages),
            ct);
    }
}
