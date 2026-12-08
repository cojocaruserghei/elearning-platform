using System.Reflection;
using EducationPlatform.Api.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EducationPlatform.UnitTests.Api.Hubs;

/// <summary>022 contracts/notifications-hub.md "Connection": signed-in roles only, send-only.</summary>
public sealed class NotificationsHubTests
{
    [Fact]
    public void Hub_RequiresASignedInRole()
    {
        var attribute = typeof(NotificationsHub).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal("Admin,Teacher,Student", attribute.Roles);
    }

    [Fact]
    public void Hub_DeclaresNoClientMethods()
    {
        var methods = typeof(NotificationsHub).GetMethods(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        Assert.Empty(methods);
        Assert.True(typeof(Hub).IsAssignableFrom(typeof(NotificationsHub)));
    }
}
