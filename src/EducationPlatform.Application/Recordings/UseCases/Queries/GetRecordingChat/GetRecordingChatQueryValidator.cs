using FluentValidation;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingChat;

public sealed class GetRecordingChatQueryValidator : AbstractValidator<GetRecordingChatQuery>
{
    public GetRecordingChatQueryValidator()
    {
        RuleFor(query => query.RecordingId).NotEmpty();
    }
}
