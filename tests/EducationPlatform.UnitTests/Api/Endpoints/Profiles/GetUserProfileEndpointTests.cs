using EducationPlatform.Api.Endpoints.Profiles;
using EducationPlatform.Api.Endpoints.Profiles.DTO;
using EducationPlatform.Application.Profiles.Models;
using EducationPlatform.Application.Profiles.UseCases.Queries.GetUserProfile;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;
using static EducationPlatform.UnitTests.Api.Endpoints.Profiles.ProfileEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Profiles;

/// <summary>contracts/profiles-api.md, <c>GET /api/users/{id}/profile</c>.</summary>
public sealed class GetUserProfileEndpointTests
{
    private static readonly UserProfile Full = new(
        Guid.NewGuid(), "Ana Popescu", "ana@example.test", null, null, "Bio", "ro",
        new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero), ["Student"], false);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Full_ReturnsEveryFieldWithViewFull()
    {
        Returns(GetUserProfileResult.FullView(Full, "https://storage.test/a.webp"));

        var body = await ReadJsonAsync((await SendAsync()).HttpContext);

        Assert.Equal("Full", body.Prop("view").GetString());
        Assert.Equal("ana@example.test", body.Prop("email").GetString());
        Assert.Equal("ro", body.Prop("preferredLanguage").GetString());
        Assert.False(body.Prop("isActive").GetBoolean());
        Assert.False(body.HasProp("avatarStatus"));
    }

    [Fact]
    public async Task Limited_ReturnsNameAvatarAndBioOnly()
    {
        Returns(GetUserProfileResult.LimitedView(new LimitedUserProfile(Full.Id, "Ana Popescu", null, "Bio"), null));

        var body = await ReadJsonAsync((await SendAsync()).HttpContext);

        Assert.Equal(
            ["avatarurl", "bio", "displayname", "id", "view"],
            body.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).Order());
        Assert.Equal("Limited", body.Prop("view").GetString());
    }

    [Fact]
    public async Task NotFound_Is404()
    {
        Returns(GetUserProfileResult.Failure(GetUserProfileError.NotFound));

        var endpoint = await SendAsync();

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    private void Returns(GetUserProfileResult result) =>
        sender.Setup(x => x.Send(new GetUserProfileQuery(Full.Id), It.IsAny<CancellationToken>())).ReturnsAsync(result);

    private async Task<GetUserProfileEndpoint> SendAsync()
    {
        var endpoint = Create<GetUserProfileEndpoint>(sender.Object);
        await endpoint.HandleAsync(new UserProfileRequest { Id = Full.Id }, CancellationToken.None);
        return endpoint;
    }
}
