using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;

public sealed class GetLiveClassroomQueryValidator
    : AbstractValidator<GetLiveClassroomQuery>
{
    public GetLiveClassroomQueryValidator()
    {
        RuleFor(query => query.ClassroomId)
            .NotEmpty();
    }
}
