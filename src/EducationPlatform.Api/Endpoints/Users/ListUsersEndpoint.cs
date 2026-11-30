using EducationPlatform.Infrastructure.Identity;
using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.Api.Endpoints.Users;

public sealed class ListUsersEndpoint(
    UserManager<ApplicationUser> userManager)
    : Endpoint<ListUsersRequest>
{
    public override void Configure()
    {
        Get("/api/users");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(
        ListUsersRequest request,
        CancellationToken ct)
    {
        const int maxPageSize = 100;

        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, maxPageSize);

        var query = userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.Email);

        var totalCount = await query.CountAsync(ct);

        var users = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new
            {
                user.Id,
                user.Email,
                user.UserName,
                user.EmailConfirmed,
                user.IsActive
            })
            .ToListAsync(ct);

        await Send.OkAsync(new
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize),
            Items = users
        }, ct);
    }
}
