using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Commands.DeclineInvitation;

/// <summary>Spec 008 research R11: the invited student declines for good.</summary>
public sealed record DeclineInvitationCommand(Guid InvitationId) : IRequest<DeclineInvitationResult>;
