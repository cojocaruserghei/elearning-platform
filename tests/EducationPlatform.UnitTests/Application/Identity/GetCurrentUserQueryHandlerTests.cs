using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.Interfaces;
using EducationPlatform.Application.Identity.UseCases.Queries.GetCurrentUser;
using EducationPlatform.Application.Profiles.Services;
using Moq;

namespace EducationPlatform.UnitTests.Application.Identity;

/// <summary>014: <c>GET /api/users/me</c> carries the avatar link and the preferred language.</summary>
public sealed class GetCurrentUserQueryHandlerTests
{
    private readonly Mock<IIdentityService> identity = new(MockBehavior.Strict);
    private readonly Mock<IFileStorage> storage = new(MockBehavior.Strict);

    [Fact]
    public async Task ReturnsASignedAvatarLink_AndTheLanguage()
    {
        var userId = Guid.NewGuid();
        var account = IdentityTestData.Account(userId, roles: ["Student"]) with
        {
            AvatarKey = "users/a/avatars/1.webp",
            PreferredLanguage = "ro"
        };
        identity.Setup(x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>())).ReturnsAsync(account);
        storage
            .Setup(x => x.GetStreamUrl("users/a/avatars/1.webp", "image/webp", TimeSpan.FromMinutes(60)))
            .Returns(new SignedUrl(new Uri("https://storage.test/1.webp"), DateTimeOffset.UnixEpoch));

        var result = await Handle(userId);

        Assert.Equal("https://storage.test/1.webp", result.AvatarUrl);
        Assert.Equal("ro", result.User!.PreferredLanguage);
    }

    [Fact]
    public async Task NoAvatar_HasNoLink()
    {
        var userId = Guid.NewGuid();
        identity
            .Setup(x => x.FindByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(IdentityTestData.Account(userId));

        var result = await Handle(userId);

        Assert.True(result.Succeeded);
        Assert.Null(result.AvatarUrl);
    }

    private Task<GetCurrentUserResult> Handle(Guid userId) =>
        new GetCurrentUserQueryHandler(
                IdentityTestData.CurrentUser(userId, "Student").Object,
                identity.Object,
                new AvatarUrls(storage.Object, new ProfileOptions()))
            .Handle(new GetCurrentUserQuery(), CancellationToken.None);
}
