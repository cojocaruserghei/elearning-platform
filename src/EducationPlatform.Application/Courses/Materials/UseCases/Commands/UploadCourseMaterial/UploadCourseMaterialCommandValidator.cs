using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;

/// <summary>
/// Field rules (data-model.md <c>CourseMaterial.Title</c>, <c>CourseMaterial.Description</c>,
/// <c>CourseMaterial.FileName</c>). Size and type are checked by the handler, which returns their own
/// error codes.
/// </summary>
public sealed class UploadCourseMaterialCommandValidator : AbstractValidator<UploadCourseMaterialCommand>
{
    public UploadCourseMaterialCommandValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();

        RuleFor(x => x.Content).NotNull();

        RuleFor(x => x.FileName)
            .NotEmpty()
            .Must(name => CourseMaterial.SanitizeFileName(name) is not null)
            .WithMessage("The file name is not usable.");

        RuleFor(x => x.Title)
            .Must(title => title is null || title.Trim().Length <= CourseMaterial.MaxTitleLength)
            .WithMessage($"The title must be at most {CourseMaterial.MaxTitleLength} characters.");

        RuleFor(x => x.Description)
            .Must(text => text is null || text.Trim().Length <= CourseMaterial.MaxDescriptionLength)
            .WithMessage($"The description must be at most {CourseMaterial.MaxDescriptionLength} characters.");
    }
}
