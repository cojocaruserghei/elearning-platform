using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomMessages;

public sealed class GetClassroomMessagesQueryValidator
    : AbstractValidator<GetClassroomMessagesQuery>
{
    public GetClassroomMessagesQueryValidator()
    {
        RuleFor(query => query.ClassroomId)
            .NotEmpty();

        RuleFor(query => query.Limit)
            .InclusiveBetween(1, 100);
    }
}
