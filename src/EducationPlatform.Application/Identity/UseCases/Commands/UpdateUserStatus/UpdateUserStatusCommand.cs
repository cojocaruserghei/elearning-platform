using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserStatus;

/// <summary>005 US6: activates or deactivates a user.</summary>
public sealed record UpdateUserStatusCommand(
    Guid UserId,
    bool IsActive) : IRequest<UpdateUserStatusResult>;
