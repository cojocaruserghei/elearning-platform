using EducationPlatform.Domain.Entities;
using FluentValidation;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;

public sealed class ShareClassroomMaterialCommandValidator
    : AbstractValidator<ShareClassroomMaterialCommand>
{
    public ShareClassroomMaterialCommandValidator()
    {
        RuleFor(command => command.ClassroomId)
            .NotEmpty();

        RuleFor(command => command.MaterialId)
            .NotEmpty();

        RuleFor(command => command.Content)
            .Must(content => content is null || content.Trim().Length <= ClassroomMessage.MaxContentLength)
            .WithMessage("Message cannot exceed 2000 characters.");
    }
}
