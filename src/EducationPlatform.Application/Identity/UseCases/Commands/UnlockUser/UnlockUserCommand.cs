using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UnlockUser;

/// <summary>005 Gap 10: an admin ends a user's lockout early.</summary>
public sealed record UnlockUserCommand(
    Guid UserId) : IRequest<UnlockUserResult>;
