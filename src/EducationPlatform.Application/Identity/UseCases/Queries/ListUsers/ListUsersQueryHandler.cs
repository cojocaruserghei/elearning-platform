using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;

public sealed class ListUsersQueryHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<ListUsersQuery, ListUsersResult>
{
    public async Task<ListUsersResult> Handle(
        ListUsersQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return ListUsersResult.Failure(ListUsersError.Forbidden);
        }

        var page = await identityService.ListAsync(
            new UserListFilter(
                string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim(),
                string.IsNullOrWhiteSpace(request.Role) ? null : request.Role.Trim(),
                ParseStatus(request.Status, out var isActive) ? isActive : null,
                request.PageNumber,
                request.PageSize),
            cancellationToken);

        return ListUsersResult.Success(
            page.Items,
            page.TotalCount,
            request.PageNumber,
            request.PageSize);
    }

    /// <summary>Reads <c>active</c> or <c>inactive</c>, ignoring case; empty means both.</summary>
    internal static bool ParseStatus(string? status, out bool? isActive)
    {
        isActive = status?.Trim().ToLowerInvariant() switch
        {
            null or "" => null,
            "active" => true,
            "inactive" => false,
            _ => null
        };

        return isActive is not null || string.IsNullOrWhiteSpace(status);
    }
}
