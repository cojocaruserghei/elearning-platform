using FluentValidation;

namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;

public sealed class GetUserProfileQueryValidator : AbstractValidator<GetUserProfileQuery>
{
    public GetUserProfileQueryValidator()
    {
        RuleFor(query => query.UserId).NotEmpty();
    }
}
