using System.Security.Claims;
using EducationPlatform.Application.Common.Interfaces;

namespace EducationPlatform.Api.Services;

public sealed class CurrentUser(
    IHttpContextAccessor httpContextAccessor)
    : ICurrentUser
{
    private ClaimsPrincipal? User =>
        httpContextAccessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var value = User?.FindFirstValue(ClaimTypes.NameIdentifier);

            return Guid.TryParse(value, out var userId)
                ? userId
                : null;
        }
    }

    public bool IsAuthenticated =>
        User?.Identity?.IsAuthenticated ?? false;

    public IReadOnlyCollection<string> Roles =>
        User?.FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .ToArray() ?? [];

    public bool IsInRole(string role) =>
        User?.IsInRole(role) ?? false;
}
