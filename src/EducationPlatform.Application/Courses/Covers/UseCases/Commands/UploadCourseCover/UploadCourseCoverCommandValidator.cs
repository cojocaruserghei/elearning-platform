using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.Courses.Covers.UseCases.Commands.UploadCourseCover;

/// <summary>
/// The size and crop rules (019 data-model.md <c>CourseCoverRules.MaxBytes</c> and <c>CoverCropArea</c>).
/// The type check needs the file's bytes and is in the handler.
/// </summary>
public sealed class UploadCourseCoverCommandValidator : AbstractValidator<UploadCourseCoverCommand>
{
    public UploadCourseCoverCommandValidator()
    {
        RuleFor(command => command.Content).NotNull();

        RuleFor(command => command.Length)
            .GreaterThan(0)
            .WithMessage("The file is empty or missing.")
            .LessThanOrEqualTo(CourseCoverRules.MaxBytes)
            .WithMessage("A picture can be at most 5 MB.");

        RuleFor(command => command)
            .Must(command => CoverCropArea.IsValid(
                command.CropX,
                command.CropY,
                command.CropWidth,
                command.CropHeight))
            .WithName("crop")
            .OverridePropertyName("crop")
            .WithMessage(
                $"The cover area must be 16:9 and at least {CoverCropArea.MinWidth} x {CoverCropArea.MinHeight} pixels.");
    }
}
