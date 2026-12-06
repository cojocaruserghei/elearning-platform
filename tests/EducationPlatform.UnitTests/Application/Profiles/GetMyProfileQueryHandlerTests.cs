using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using EducationPlatform.Application.Profiles.UseCases.Queries.GetMyProfile;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Identity;
using Moq;

namespace EducationPlatform.UnitTests.Application.Profiles;

/// <summary>014 US1 AC1.</summary>
public sealed class GetMyProfileQueryHandlerTests
{
    private readonly FakeUserProfileStore profiles = new();
    private readonly Mock<IFileStorage> storage = new();

    [Fact]
    public async Task ReturnsTheCallersProfile_WithASignedAvatarLink()
    {
        var user = profiles.Add();
        user.AvatarKey = "users/a/avatars/1.webp";
        user.AvatarStatus = AvatarScanStatus.Clean;
        storage
            .Setup(x => x.GetStreamUrl(user.AvatarKey, "image/webp", It.IsAny<TimeSpan>()))
            .Returns(new SignedUrl(new Uri("https://storage.test/a.webp"), DateTimeOffset.UnixEpoch));

        var result = await Handle(user.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(user.Id, result.Profile!.Id);
        Assert.Equal(AvatarScanStatus.Clean, result.Profile.AvatarStatus);
        Assert.Equal("https://storage.test/a.webp", result.AvatarUrl);
    }

    [Fact]
    public async Task NoAvatar_HasNoLink()
    {
        var user = profiles.Add();

        var result = await Handle(user.Id);

        Assert.True(result.Succeeded);
        Assert.Null(result.AvatarUrl);
    }

    [Fact]
    public async Task MissingUser_IsNotFound()
    {
        var result = await Handle(Guid.NewGuid());

        Assert.Equal(GetMyProfileError.NotFound, result.Error);
    }

    [Fact]
    public async Task Anonymous_IsNotFound()
    {
        var result = await Handle(null);

        Assert.Equal(GetMyProfileError.NotFound, result.Error);
    }

    private Task<GetMyProfileResult> Handle(Guid? userId) =>
        new GetMyProfileQueryHandler(
                IdentityTestData.CurrentUser(userId, "Student").Object,
                profiles,
                new AvatarUrls(storage.Object, new ProfileOptions()))
            .Handle(new GetMyProfileQuery(), CancellationToken.None);
}
