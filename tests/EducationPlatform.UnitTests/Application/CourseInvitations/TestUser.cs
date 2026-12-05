using EducationPlatform.Application.Common.Interfaces;

namespace EducationPlatform.UnitTests.Application.CourseInvitations;

/// <summary>A signed-in caller with fixed roles, for the 008 handler tests.</summary>
public sealed class TestUser(Guid? userId, params string[] roles) : ICurrentUser
{
    public static TestUser Anonymous => new(null);

    public Guid? UserId => userId;

    public bool IsAuthenticated => userId is not null;

    public IReadOnlyCollection<string> Roles => roles;

    public bool IsInRole(string role) => roles.Contains(role);
}
