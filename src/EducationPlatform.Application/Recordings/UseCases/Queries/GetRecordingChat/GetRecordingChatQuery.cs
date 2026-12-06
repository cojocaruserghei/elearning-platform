using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingChat;

public sealed record GetRecordingChatQuery(Guid RecordingId) : IRequest<GetRecordingChatResult>;
