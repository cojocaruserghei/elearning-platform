using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using Moq;

namespace EducationPlatform.UnitTests.Application.Profiles;

public sealed class AvatarUrlsTests
{
    private readonly Mock<IFileStorage> storage = new(MockBehavior.Strict);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void For_NoKey_IsNull(string? key)
    {
        var urls = new AvatarUrls(storage.Object, new ProfileOptions());

        Assert.Null(urls.For(key));
    }

    [Fact]
    public void For_AKey_SignsAWebpStreamUrlForTheConfiguredLifetime()
    {
        var url = new Uri("https://storage.test/users/a.webp?sig=1");
        storage
            .Setup(x => x.GetStreamUrl("users/a.webp", "image/webp", TimeSpan.FromMinutes(15)))
            .Returns(new SignedUrl(url, DateTimeOffset.UnixEpoch));
        var urls = new AvatarUrls(storage.Object, new ProfileOptions { AvatarLinkMinutes = 15 });

        Assert.Equal(url.AbsoluteUri, urls.For("users/a.webp"));
    }
}
