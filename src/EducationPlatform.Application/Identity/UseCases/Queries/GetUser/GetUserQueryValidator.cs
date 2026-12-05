using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetUser;

public sealed class GetUserQueryValidator : AbstractValidator<GetUserQuery>
{
    public GetUserQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();
    }
}
