using System.Text.Json;
using EducationPlatform.Api.Endpoints.AdminDashboard;
using EducationPlatform.Api.Endpoints.AdminDashboard.DTO;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetEnrollmentTrend;
using EducationPlatform.UnitTests.Api.Endpoints.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.AdminDashboard;

public sealed class GetEnrollmentTrendEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_ReturnsTheContractShape()
    {
        sender
            .Setup(x => x.Send(
                new GetEnrollmentTrendQuery("Last12Weeks", "Europe/Chisinau"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetEnrollmentTrendResult.Success(
                TrendRange.Last12Weeks,
                "Europe/Chisinau",
                [new PeriodCount(new DateOnly(2026, 11, 30), 1, 2), new PeriodCount(new DateOnly(2026, 12, 7), 5, 3)],
                Now));
        var endpoint = Create();

        await endpoint.HandleAsync(
            new EnrollmentTrendRequest { Range = "Last12Weeks", TimeZone = "Europe/Chisinau" },
            CancellationToken.None);

        var json = await ReadJsonAsync(endpoint);
        Assert.Equal("Last12Weeks", json.GetProperty("range").GetString());
        Assert.Equal("Europe/Chisinau", json.GetProperty("timeZone").GetString());
        Assert.Equal(
            """{"periodStart":"2026-12-07","enrollments":5,"registrations":3}""",
            json.GetProperty("periods")[1].GetRawText());
        Assert.Equal("""{"enrollments":6,"registrations":5}""", json.GetProperty("totals").GetRawText());
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        Returns(GetEnrollmentTrendResult.Failure(GetEnrollmentTrendError.Forbidden));
        var endpoint = Create();

        await endpoint.HandleAsync(new EnrollmentTrendRequest(), CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_UnexpectedError_Throws()
    {
        Returns(GetEnrollmentTrendResult.Failure((GetEnrollmentTrendError)999));
        var endpoint = Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() => endpoint.HandleAsync(new EnrollmentTrendRequest(), CancellationToken.None));
    }

    private void Returns(GetEnrollmentTrendResult result) =>
        sender
            .Setup(x => x.Send(It.IsAny<GetEnrollmentTrendQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private GetEnrollmentTrendEndpoint Create()
    {
        var endpoint = Factory.Create<GetEnrollmentTrendEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static async Task<JsonElement> ReadJsonAsync(GetEnrollmentTrendEndpoint endpoint)
    {
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext);

        // The unit test host has no naming policy; the API writes camelCase (AdminDashboardEndpointsHttpTests).
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        return JsonSerializer.SerializeToElement(JsonSerializer.Deserialize<EnrollmentTrendResponse>(body, json), json);
    }
}
