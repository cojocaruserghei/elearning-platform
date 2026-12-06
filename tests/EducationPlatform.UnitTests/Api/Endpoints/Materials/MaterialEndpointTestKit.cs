using System.Text.Json;
using FastEndpoints;
using Microsoft.AspNetCore.Http;

namespace EducationPlatform.UnitTests.Api.Endpoints.Materials;

/// <summary>Shared helpers for the spec 012 endpoint tests.</summary>
internal static class MaterialEndpointTestKit
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static TEndpoint Create<TEndpoint>(object sender, Guid courseId, Guid? itemId = null, string itemRouteName = "MaterialId")
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender);
        endpoint.HttpContext.Request.RouteValues["CourseId"] = courseId;
        if (itemId is not null)
        {
            endpoint.HttpContext.Request.RouteValues[itemRouteName] = itemId.Value;
        }

        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    public static async Task<JsonElement> ReadJsonAsync(HttpContext httpContext)
    {
        httpContext.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(httpContext.Response.Body);
        return document.RootElement.Clone();
    }

    public static async Task<T> ReadAsync<T>(HttpContext httpContext)
    {
        httpContext.Response.Body.Position = 0;
        return (await JsonSerializer.DeserializeAsync<T>(httpContext.Response.Body, Json))!;
    }

    public static async Task<string?> ReadErrorAsync(HttpContext httpContext) =>
        (await ReadJsonAsync(httpContext)).GetProperty("error").GetString();
}
