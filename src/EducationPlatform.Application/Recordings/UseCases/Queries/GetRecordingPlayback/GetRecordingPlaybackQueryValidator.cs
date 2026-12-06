using FluentValidation;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlayback;

public sealed class GetRecordingPlaybackQueryValidator : AbstractValidator<GetRecordingPlaybackQuery>
{
    public GetRecordingPlaybackQueryValidator()
    {
        RuleFor(query => query.RecordingId).NotEmpty();
    }
}
