using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.UpdateUserRoles;

/// <summary>005 US6: replaces a user's roles with the given full list.</summary>
public sealed record UpdateUserRolesCommand(
    Guid UserId,
    IReadOnlyList<string> Roles) : IRequest<UpdateUserRolesResult>;
