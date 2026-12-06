using FluentValidation;

namespace EducationPlatform.Application.Recordings.UseCases.Commands.DeleteRecording;

public sealed class DeleteRecordingCommandValidator : AbstractValidator<DeleteRecordingCommand>
{
    public DeleteRecordingCommandValidator()
    {
        RuleFor(command => command.RecordingId).NotEmpty();
    }
}
