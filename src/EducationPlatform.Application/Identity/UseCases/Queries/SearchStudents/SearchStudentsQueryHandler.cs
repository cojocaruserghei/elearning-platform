using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.Interfaces;
using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;

public sealed class SearchStudentsQueryHandler(
    ICurrentUser currentUser,
    IIdentityService identityService)
    : IRequestHandler<SearchStudentsQuery, SearchStudentsResult>
{
    public async Task<SearchStudentsResult> Handle(
        SearchStudentsQuery request,
        CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(IdentityRules.TeacherRole) &&
            !currentUser.IsInRole(IdentityRules.AdminRole))
        {
            return SearchStudentsResult.Failure(SearchStudentsError.Forbidden);
        }

        var (items, totalCount) = await identityService.SearchStudentsAsync(
            request.Search.Trim(),
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return SearchStudentsResult.Success(items, totalCount, request.PageNumber, request.PageSize);
    }
}
