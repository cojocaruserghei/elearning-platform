using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecording;

public sealed record GetRecordingQuery(Guid RecordingId) : IRequest<GetRecordingResult>;
