using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Notifications;
using Microsoft.Extensions.Options;

namespace EducationPlatform.UnitTests.Infrastructure.Notifications;

public sealed class SignedUnsubscribeLinksTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void For_BuildsTheOneClickAndPageUrls_WithTheSameToken()
    {
        var links = Links("https://api.example.com/", "https://app.example.com");

        var result = links.For(UserId);

        Assert.StartsWith("https://api.example.com/api/notifications/unsubscribe?token=", result.OneClickUrl.AbsoluteUri);
        Assert.StartsWith("https://app.example.com/unsubscribe?token=", result.PageUrl.AbsoluteUri);
        Assert.Equal(result.OneClickUrl.Query, result.PageUrl.Query);
    }

    [Fact]
    public void For_TokenRoundTripsThroughVerify()
    {
        var links = Links("https://api.example.com", "https://app.example.com");

        var query = links.For(UserId).PageUrl.Query;
        var token = Uri.UnescapeDataString(query["?token=".Length..]);

        Assert.Equal(UserId, links.Verify(token));
        Assert.Null(links.Verify(token + "x"));
    }

    [Fact]
    public void For_BaseUrlWithAPath_KeepsThePath()
    {
        var links = Links("https://example.com/platform", "https://example.com/app/");

        var result = links.For(UserId);

        Assert.StartsWith("https://example.com/platform/api/notifications/unsubscribe?token=", result.OneClickUrl.AbsoluteUri);
        Assert.StartsWith("https://example.com/app/unsubscribe?token=", result.PageUrl.AbsoluteUri);
    }

    private static SignedUnsubscribeLinks Links(string apiBaseUrl, string appBaseUrl)
    {
        var settings = NotificationTestSettings.With((1, NotificationTestSettings.KeyOne));
        settings.ApiPublicBaseUrl = apiBaseUrl;
        var options = Options.Create(settings);

        return new SignedUnsubscribeLinks(
            new UnsubscribeTokenSigner(options),
            options,
            Options.Create(new EmailSettings { PublicBaseUrl = appBaseUrl }));
    }
}
