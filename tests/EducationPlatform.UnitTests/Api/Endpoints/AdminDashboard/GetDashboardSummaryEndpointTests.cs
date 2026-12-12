using System.Text.Json;
using EducationPlatform.Api.Endpoints.AdminDashboard;
using EducationPlatform.Api.Endpoints.AdminDashboard.DTO;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetDashboardSummary;
using EducationPlatform.UnitTests.Api.Endpoints.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.AdminDashboard;

public sealed class GetDashboardSummaryEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_ReturnsTheContractShape()
    {
        Returns(GetDashboardSummaryResult.Success(new DashboardCounts(3, 5, 2, 10, 6, 4, 7200, 7, 14_680_064), Now));
        var endpoint = Create();

        await endpoint.HandleAsync(CancellationToken.None);

        var json = await ReadJsonAsync(endpoint);
        Assert.Equal("""{"draft":3,"published":5,"archived":2,"total":10}""", json.GetProperty("courses").GetRawText());
        Assert.Equal("""{"enrolled":6,"notEnrolled":4,"total":10}""", json.GetProperty("students").GetRawText());
        Assert.Equal("""{"count":4,"totalSeconds":7200}""", json.GetProperty("recordings").GetRawText());
        Assert.Equal("""{"count":7,"totalBytes":14680064}""", json.GetProperty("documents").GetRawText());
        Assert.Equal(Now, json.GetProperty("generatedAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        Returns(GetDashboardSummaryResult.Failure(GetDashboardSummaryError.Forbidden));
        var endpoint = Create();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_UnexpectedError_Throws()
    {
        Returns(GetDashboardSummaryResult.Failure((GetDashboardSummaryError)999));
        var endpoint = Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() => endpoint.HandleAsync(CancellationToken.None));
    }

    private void Returns(GetDashboardSummaryResult result) =>
        sender
            .Setup(x => x.Send(It.IsAny<GetDashboardSummaryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private GetDashboardSummaryEndpoint Create()
    {
        var endpoint = Factory.Create<GetDashboardSummaryEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static async Task<JsonElement> ReadJsonAsync(GetDashboardSummaryEndpoint endpoint)
    {
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext);

        // The unit test host has no naming policy; the API writes camelCase (AdminDashboardEndpointsHttpTests).
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        return JsonSerializer.SerializeToElement(JsonSerializer.Deserialize<DashboardSummaryResponse>(body, json), json);
    }
}
