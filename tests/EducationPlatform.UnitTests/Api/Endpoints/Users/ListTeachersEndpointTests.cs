using System.Text.Json;
using EducationPlatform.Api.Endpoints.Users;
using EducationPlatform.Api.Endpoints.Users.DTO;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.ListTeachers;
using EducationPlatform.UnitTests.Api.Endpoints.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Users;

public sealed class ListTeachersEndpointTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_ReturnsThePageInTheContractShape()
    {
        var teacherId = Guid.NewGuid();
        sender
            .Setup(x => x.Send(new ListTeachersQuery("mar", 2, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListTeachersResult.Success([new TeacherOption(teacherId, "Maria")], 11, 2, 10));
        var endpoint = Create();

        await endpoint.HandleAsync(
            new ListTeachersRequest { Search = "mar", Page = 2, PageSize = 10 },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext);
        var response = JsonSerializer.Deserialize<TeacherListResponse>(body, Json)!;
        Assert.Equal(new TeacherOptionResponse(teacherId, "Maria"), Assert.Single(response.Items));
        Assert.Equal(11, response.TotalCount);
        Assert.Equal(2, response.PageNumber);
        Assert.Equal(10, response.PageSize);
        Assert.Equal(2, response.TotalPages);
    }

    // 007 data-model.md TeacherOption: the picker gets the ID and display name and nothing else.
    [Fact]
    public void TeacherOption_SerializesOnlyIdAndDisplayName()
    {
        var json = JsonSerializer.SerializeToElement(
            TeacherOptionResponse.From(new TeacherOption(Guid.NewGuid(), "Maria")),
            Json);

        Assert.Equal(
            ["displayName", "id"],
            json.EnumerateObject().Select(property => property.Name).Order());
    }

    [Fact]
    public void Request_DefaultsToTheFirstPageOfTwenty()
    {
        var request = new ListTeachersRequest();

        Assert.Equal(1, request.Page);
        Assert.Equal(20, request.PageSize);
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        sender
            .Setup(x => x.Send(It.IsAny<ListTeachersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListTeachersResult.Failure(ListTeachersError.Forbidden));
        var endpoint = Create();

        await endpoint.HandleAsync(new ListTeachersRequest(), CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_UnexpectedError_Throws()
    {
        sender
            .Setup(x => x.Send(It.IsAny<ListTeachersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ListTeachersResult.Failure((ListTeachersError)999));
        var endpoint = Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            endpoint.HandleAsync(new ListTeachersRequest(), CancellationToken.None));
    }

    private ListTeachersEndpoint Create()
    {
        var endpoint = Factory.Create<ListTeachersEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }
}
