using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetClassroomChatHistory;

public sealed class GetClassroomChatHistoryQueryValidator
    : AbstractValidator<GetClassroomChatHistoryQuery>
{
    public GetClassroomChatHistoryQueryValidator()
    {
        RuleFor(query => query.ClassroomId).NotEmpty();
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}
