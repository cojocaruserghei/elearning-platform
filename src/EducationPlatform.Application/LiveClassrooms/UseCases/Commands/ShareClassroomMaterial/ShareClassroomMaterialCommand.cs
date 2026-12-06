using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.ShareClassroomMaterial;

/// <summary>The course's teacher shares a course material in the classroom chat (017 FR-012).</summary>
public sealed record ShareClassroomMaterialCommand(
    Guid ClassroomId,
    Guid MaterialId,
    string? Content)
    : IRequest<ShareClassroomMaterialResult>;
