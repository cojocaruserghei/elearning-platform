using FluentValidation;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyCourseSessions;

public sealed class GetMyCourseSessionsQueryValidator
    : AbstractValidator<GetMyCourseSessionsQuery>
{
    /// <summary>The longest range a calendar can ask for (003 FR-013).</summary>
    public static readonly TimeSpan MaxRange = TimeSpan.FromDays(62);

    public GetMyCourseSessionsQueryValidator()
    {
        RuleFor(x => x.From)
            .NotNull();

        RuleFor(x => x.To)
            .NotNull();

        RuleFor(x => x.To)
            .GreaterThan(x => x.From)
            .WithMessage("'to' must be later than 'from'.")
            .When(x => x.From is not null && x.To is not null);

        RuleFor(x => x)
            .Must(x => x.To!.Value - x.From!.Value <= MaxRange)
            .WithName("To")
            .WithMessage($"The range can be at most {MaxRange.TotalDays} days.")
            .When(x => x.From is not null && x.To is not null && x.To > x.From);

        RuleFor(x => x.Status)
            .IsInEnum()
            .When(x => x.Status is not null);
    }
}
