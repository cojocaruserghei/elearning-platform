using FluentValidation;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecording;

public sealed class GetRecordingQueryValidator : AbstractValidator<GetRecordingQuery>
{
    public GetRecordingQueryValidator()
    {
        RuleFor(query => query.RecordingId).NotEmpty();
    }
}
