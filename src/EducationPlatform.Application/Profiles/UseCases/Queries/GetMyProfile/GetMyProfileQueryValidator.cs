using FluentValidation;

namespace EducationPlatform.Application.Profiles.UseCases.Queries.GetMyProfile;

/// <summary>The query has no input; the validator keeps the use-case folder complete.</summary>
public sealed class GetMyProfileQueryValidator : AbstractValidator<GetMyProfileQuery>;
