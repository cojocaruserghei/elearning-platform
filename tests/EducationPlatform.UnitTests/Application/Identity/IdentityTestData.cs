using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using Moq;

namespace EducationPlatform.UnitTests.Application.Identity;

internal static class IdentityTestData
{
    public static readonly AuthTokens Tokens = new(
        "access-token",
        TimeSpan.FromMinutes(15),
        "refresh-token",
        new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));

    public static UserAccount Account(
        Guid? id = null,
        bool isActive = true,
        params string[] roles) =>
        new(
            id ?? Guid.NewGuid(),
            "user@example.com",
            "user@example.com",
            "Test User",
            false,
            isActive,
            null,
            roles);

    public static Mock<ICurrentUser> CurrentUser(Guid? userId, params string[] roles)
    {
        var currentUser = new Mock<ICurrentUser>();
        currentUser.SetupGet(x => x.UserId).Returns(userId);
        currentUser.SetupGet(x => x.IsAuthenticated).Returns(userId is not null);
        currentUser.SetupGet(x => x.Roles).Returns(roles);
        currentUser.Setup(x => x.IsInRole(It.IsAny<string>()))
            .Returns<string>(role => roles.Contains(role));
        return currentUser;
    }
}
