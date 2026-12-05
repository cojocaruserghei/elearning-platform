using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetMyInvitations;

/// <summary>Spec 008 research R12: the caller's usable invitations, by ID or email, newest first.</summary>
public sealed record GetMyInvitationsQuery : IRequest<GetMyInvitationsResult>;
