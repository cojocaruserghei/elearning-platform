using System.Text.Json;
using FastEndpoints;
using Microsoft.AspNetCore.Http;

namespace EducationPlatform.UnitTests.Api.Endpoints.Profiles;

/// <summary>Shared helpers for the 014 endpoint tests.</summary>
internal static class ProfileEndpointTestKit
{
    public static TEndpoint Create<TEndpoint>(object sender)
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    /// <summary>A property by name, ignoring case: the test factory keeps the C# names.</summary>
    public static JsonElement Prop(this JsonElement element, string name) =>
        element.EnumerateObject().Single(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)).Value;

    public static bool HasProp(this JsonElement element, string name) =>
        element.EnumerateObject().Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
}
