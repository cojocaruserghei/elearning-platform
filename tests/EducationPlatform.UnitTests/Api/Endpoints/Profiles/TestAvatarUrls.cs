using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Profiles.Services;
using FastEndpoints;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Profiles;

/// <summary>An <see cref="AvatarUrls"/> that signs every key as <c>https://storage.test/{key}</c>.</summary>
internal static class TestAvatarUrls
{
    public static AvatarUrls Create()
    {
        var storage = new Mock<IFileStorage>();
        storage
            .Setup(x => x.GetStreamUrl(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>()))
            .Returns<string, string, TimeSpan>((key, _, _) =>
                new SignedUrl(new Uri($"https://storage.test/{key}"), DateTimeOffset.UnixEpoch));
        return new AvatarUrls(storage.Object, new ProfileOptions());
    }

    /// <summary>Creates the endpoint with the sender, and an <see cref="AvatarUrls"/> when it takes one.</summary>
    public static TEndpoint Endpoint<TEndpoint>(object sender)
        where TEndpoint : class, IEndpoint
    {
        var takesUrls = typeof(TEndpoint).GetConstructors()
            .Any(constructor => constructor.GetParameters().Any(p => p.ParameterType == typeof(AvatarUrls)));
        return takesUrls ? Factory.Create<TEndpoint>(sender, Create()) : Factory.Create<TEndpoint>(sender);
    }
}
