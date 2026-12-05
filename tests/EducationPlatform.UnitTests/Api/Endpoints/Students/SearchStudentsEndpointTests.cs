using System.Text.Json;
using EducationPlatform.Api.Endpoints.Students;
using EducationPlatform.Api.Endpoints.Students.DTO;
using EducationPlatform.Application.Identity.DTO;
using EducationPlatform.Application.Identity.UseCases.Queries.SearchStudents;
using EducationPlatform.UnitTests.Api.Endpoints.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Students;

public sealed class SearchStudentsEndpointTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_ReturnsThePageWithoutEmails()
    {
        var studentId = Guid.NewGuid();
        sender
            .Setup(x => x.Send(new SearchStudentsQuery("ana", 2, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SearchStudentsResult.Success([new StudentOption(studentId, "Ana", null)], 11, 2, 10));
        var endpoint = Create();

        await endpoint.HandleAsync(
            new SearchStudentsRequest { Search = "ana", Page = 2, PageSize = 10 },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext);
        var response = JsonSerializer.Deserialize<StudentListResponse>(body, Json)!;
        Assert.Equal(new StudentOptionResponse(studentId, "Ana", null), Assert.Single(response.Items));
        Assert.Equal(2, response.TotalPages);
    }

    // FR-014: the picker gets the ID, display name and avatar, never an email.
    [Fact]
    public void StudentOption_SerializesOnlyIdDisplayNameAndAvatar()
    {
        var json = JsonSerializer.SerializeToElement(
            StudentOptionResponse.From(new StudentOption(Guid.NewGuid(), "Ana", null)),
            Json);

        Assert.Equal(
            ["avatarUrl", "displayName", "id"],
            json.EnumerateObject().Select(property => property.Name).Order());
    }

    [Fact]
    public void Request_DefaultsToTheFirstPageOfTwenty()
    {
        var request = new SearchStudentsRequest();

        Assert.Equal(1, request.Page);
        Assert.Equal(20, request.PageSize);
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        sender
            .Setup(x => x.Send(It.IsAny<SearchStudentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SearchStudentsResult.Failure(SearchStudentsError.Forbidden));
        var endpoint = Create();

        await endpoint.HandleAsync(new SearchStudentsRequest { Search = "ana" }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }

    private SearchStudentsEndpoint Create()
    {
        var endpoint = Factory.Create<SearchStudentsEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }
}
