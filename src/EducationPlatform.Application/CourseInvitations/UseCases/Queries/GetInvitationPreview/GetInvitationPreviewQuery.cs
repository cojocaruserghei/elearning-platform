using MediatR;

namespace EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetInvitationPreview;

/// <summary>Spec 008 research R10: what anyone holding the link may see, before signing in.</summary>
public sealed record GetInvitationPreviewQuery(string Token) : IRequest<GetInvitationPreviewResult>;
