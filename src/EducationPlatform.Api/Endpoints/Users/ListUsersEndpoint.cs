using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.ListUsers;
using EducationPlatform.Application.Profiles.Services;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.Users;

public sealed class ListUsersEndpoint(ISender sender, AvatarUrls avatarUrls) : Endpoint<ListUsersRequest>
{
    public override void Configure()
    {
        Get("/api/users");
        Policies("AdminOnly");
    }

    public override async Task HandleAsync(ListUsersRequest req, CancellationToken ct)
    {
        var result = await sender.Send(
            new ListUsersQuery(req.Search, req.Role, req.Status, req.Page, req.PageSize),
            ct);

        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case ListUsersError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                default:
                    throw new InvalidOperationException($"Unexpected list users error: {result.Error}");
            }
        }

        await Send.OkAsync(
            new UserListResponse(
                result.Items!.Select(user => UserResponse.From(user, avatarUrls.For(user.AvatarKey))).ToArray(),
                result.PageNumber,
                result.PageSize,
                result.TotalCount,
                result.TotalPages),
            ct);
    }
}
