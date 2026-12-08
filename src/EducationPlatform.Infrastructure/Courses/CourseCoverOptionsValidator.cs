using EducationPlatform.Application.Courses.Covers;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Courses;

/// <summary>Validates <see cref="CourseCoverOptions"/> on start: every value must be positive (019 data-model.md).</summary>
public sealed class CourseCoverOptionsValidator : IValidateOptions<CourseCoverOptions>
{
    public ValidateOptionsResult Validate(string? name, CourseCoverOptions options)
    {
        var errors = new List<string>();

        if (options.SignedLinkMinutes <= 0)
        {
            errors.Add("CourseCovers:SignedLinkMinutes must be positive.");
        }

        if (options.PublicCacheSeconds <= 0)
        {
            errors.Add("CourseCovers:PublicCacheSeconds must be positive.");
        }

        if (options.PendingRescanAfterMinutes <= 0)
        {
            errors.Add("CourseCovers:PendingRescanAfterMinutes must be positive.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
