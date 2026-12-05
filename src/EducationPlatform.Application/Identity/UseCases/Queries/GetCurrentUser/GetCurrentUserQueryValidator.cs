using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;

/// <summary>The query has no input; the validator keeps the use-case folder complete.</summary>
public sealed class GetCurrentUserQueryValidator : AbstractValidator<GetCurrentUserQuery>;
