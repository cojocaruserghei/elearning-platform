using FluentValidation;

namespace EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;

public sealed class GetEnrollmentTrendQueryValidator : AbstractValidator<GetEnrollmentTrendQuery>
{
    public const int MaxTimeZoneLength = 64;

    public GetEnrollmentTrendQueryValidator()
    {
        RuleFor(x => x.Range)
            .Must(value => GetEnrollmentTrendInput.TryParseRange(value, out _))
            .WithMessage("The range must be Last30Days, Last12Weeks or Last12Months.");

        RuleFor(x => x.TimeZone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(MaxTimeZoneLength)
            .Must(GetEnrollmentTrendInput.IsTimeZone)
            .WithMessage("The time zone is unknown.");
    }
}
