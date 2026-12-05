using FluentValidation;

namespace EducationPlatform.Application.Identity.UseCases.Commands.RefreshTokens;

public sealed class RefreshTokensCommandValidator : AbstractValidator<RefreshTokensCommand>
{
    /// <summary>Issued tokens are 43 characters; anything far longer is not one of ours.</summary>
    public const int MaxRefreshTokenLength = 512;

    public RefreshTokensCommandValidator()
    {
        // A missing token is not a validation error: the handler answers 401 for it.
        RuleFor(x => x.RefreshToken)
            .MaximumLength(MaxRefreshTokenLength);
    }
}
