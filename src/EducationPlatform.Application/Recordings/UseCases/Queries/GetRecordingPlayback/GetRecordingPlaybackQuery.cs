using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlayback;

public sealed record GetRecordingPlaybackQuery(Guid RecordingId) : IRequest<GetRecordingPlaybackResult>;
