using System.Security.Claims;
using EducationPlatform.Api.Services;
using Microsoft.AspNetCore.Http;

namespace EducationPlatform.UnitTests.Api.Services;

public sealed class CurrentUserTests
{
    // 005 FR-011.
    [Fact]
    public void AuthenticatedRequest_ReadsIdAndRolesFromClaims()
    {
        var userId = Guid.NewGuid();
        var currentUser = For(new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, "Teacher"),
                new Claim(ClaimTypes.Role, "Admin")
            ],
            "Bearer")));

        Assert.True(currentUser.IsAuthenticated);
        Assert.Equal(userId, currentUser.UserId);
        Assert.Equal(["Teacher", "Admin"], currentUser.Roles);
        Assert.True(currentUser.IsInRole("Admin"));
        Assert.False(currentUser.IsInRole("Student"));
    }

    [Fact]
    public void AnonymousRequest_HasNoIdOrRoles()
    {
        var currentUser = For(new ClaimsPrincipal(new ClaimsIdentity()));

        Assert.False(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
        Assert.Empty(currentUser.Roles);
    }

    [Fact]
    public void NonGuidIdentifier_GivesNoUserId()
    {
        var currentUser = For(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "not-a-guid")],
            "Bearer")));

        Assert.Null(currentUser.UserId);
    }

    [Fact]
    public void NoHttpContext_IsAnonymous()
    {
        var currentUser = new CurrentUser(new HttpContextAccessor());

        Assert.False(currentUser.IsAuthenticated);
        Assert.Null(currentUser.UserId);
        Assert.Empty(currentUser.Roles);
        Assert.False(currentUser.IsInRole("Admin"));
    }

    private static CurrentUser For(ClaimsPrincipal user) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = user } });
}
