using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Commands.DeleteRecording;

public sealed record DeleteRecordingCommand(Guid RecordingId) : IRequest<DeleteRecordingResult>;
