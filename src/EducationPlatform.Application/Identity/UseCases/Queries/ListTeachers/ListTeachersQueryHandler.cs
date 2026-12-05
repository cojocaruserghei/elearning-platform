using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;

/// <summary>
/// Reuses the admin user list filter with the Teacher role and active users only, and keeps just the ID
/// and display name (007 research R2).
/// </summary>
public sealed class ListTeachersQueryHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<ListTeachersQuery, ListTeachersResult>
{
    public async Task<ListTeachersResult> Handle(
        ListTeachersQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return ListTeachersResult.Failure(ListTeachersError.Forbidden);
        }

        var page = await identityService.ListAsync(
            new UserListFilter(
                string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim(),
                IdentityRules.TeacherRole,
                IsActive: true,
                request.PageNumber,
                request.PageSize),
            cancellationToken);

        return ListTeachersResult.Success(
            page.Items.Select(user => new TeacherOption(user.Id, user.DisplayName)).ToArray(),
            page.TotalCount,
            request.PageNumber,
            request.PageSize);
    }
}
