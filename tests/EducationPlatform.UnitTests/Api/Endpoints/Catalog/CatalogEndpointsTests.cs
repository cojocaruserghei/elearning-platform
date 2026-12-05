using System.Text.Json;
using System.Text.Json.Nodes;
using EducationPlatform.Api.Endpoints.Catalog;
using EducationPlatform.Api.Endpoints.Catalog.DTO;
using EducationPlatform.Application.Catalog.DTO;
using EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourse;
using EducationPlatform.Application.Catalog.UseCases.Queries.GetCatalogCourses;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Catalog;

public sealed class CatalogEndpointsTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    // 006 SC-002: the only properties a guest ever sees. Anything else fails the shape check.
    private static readonly string[] ListProperties =
        ["items", "totalCount", "pageNumber", "pageSize", "totalPages"];

    private static readonly string[] ListItemProperties =
        ["id", "title", "excerpt", "teacherDisplayName", "nextSessionStartsAt", "upcomingSessionCount"];

    private static readonly string[] DetailsProperties =
        ["id", "title", "description", "teacherDisplayName", "nextSessionStartsAt", "sessions"];

    private static readonly string[] SessionProperties =
        ["id", "title", "startsAt", "endsAt", "status"];

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task List_ReturnsThePageInTheContractShape()
    {
        var dated = new CatalogCourseSummary(Guid.NewGuid(), "Algebra", "Learn fast", "Maria", Now.AddDays(1), 2);
        var undated = new CatalogCourseSummary(Guid.NewGuid(), "Art", null, "Ion", null, 0);

        sender
            .Setup(x => x.Send(new GetCatalogCoursesQuery(2, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetCatalogCoursesResult(new CatalogCoursePage([dated, undated], 12, 2, 10)));

        var endpoint = Factory.Create<GetCatalogCoursesEndpoint>(sender.Object);

        await endpoint.HandleAsync(new GetCatalogCoursesRequest { PageNumber = 2, PageSize = 10 }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = endpoint.Response;
        Assert.Equal(12, response.TotalCount);
        Assert.Equal(2, response.PageNumber);
        Assert.Equal(10, response.PageSize);
        Assert.Equal(2, response.TotalPages);
        Assert.Collection(
            response.Items,
            item => Assert.Equal(new CatalogCourseItemResponse(dated.Id, "Algebra", "Learn fast", "Maria", Now.AddDays(1), 2), item),
            item => Assert.Equal(new CatalogCourseItemResponse(undated.Id, "Art", null, "Ion", null, 0), item));
    }

    [Fact]
    public void List_RequestDefaultsToTheFirstPageOfTwenty()
    {
        var request = new GetCatalogCoursesRequest();

        Assert.Equal(1, request.PageNumber);
        Assert.Equal(20, request.PageSize);
    }

    // 006 SC-002, FR-007: no email, user ID or other private field in the list.
    [Fact]
    public void List_SerializedResponseHasOnlyPublicProperties()
    {
        var response = CatalogCourseListResponse.From(new CatalogCoursePage(
            [new CatalogCourseSummary(Guid.NewGuid(), "Algebra", "Learn", "Maria", Now, 1)],
            1,
            1,
            20));

        var json = JsonSerializer.SerializeToNode(response, Json)!.AsObject();

        AssertProperties(ListProperties, json);
        AssertProperties(ListItemProperties, json["items"]![0]!.AsObject());
    }

    [Fact]
    public async Task Details_PublishedCourse_ReturnsItAndItsPublicSchedule()
    {
        var courseId = Guid.NewGuid();
        var live = new CatalogSession(Guid.NewGuid(), "Week 1", Now.AddMinutes(-10), Now.AddMinutes(50), CourseSessionStatus.Live);
        var scheduled = new CatalogSession(Guid.NewGuid(), "Week 2", Now.AddDays(7), Now.AddDays(7).AddHours(1), CourseSessionStatus.Scheduled);

        sender
            .Setup(x => x.Send(new GetCatalogCourseQuery(courseId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCatalogCourseResult.Success(new CatalogCourseDetails(
                courseId, "Algebra", "## Markdown", "Maria", scheduled.StartsAt, [live, scheduled])));

        var endpoint = Factory.Create<GetCatalogCourseEndpoint>(sender.Object);

        await endpoint.HandleAsync(new GetCatalogCourseRequest { Id = courseId }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = endpoint.Response;
        Assert.Equal(courseId, response.Id);
        Assert.Equal("## Markdown", response.Description);
        Assert.Equal("Maria", response.TeacherDisplayName);
        Assert.Equal(scheduled.StartsAt, response.NextSessionStartsAt);
        Assert.Collection(
            response.Sessions,
            session => Assert.Equal(new CatalogSessionResponse(live.Id, "Week 1", live.StartsAt, live.EndsAt, "Live"), session),
            session => Assert.Equal(new CatalogSessionResponse(scheduled.Id, "Week 2", scheduled.StartsAt, scheduled.EndsAt, "Scheduled"), session));
    }

    // 006 FR-006, SC-004: unknown, Draft and Archived all get the same plain 404.
    [Fact]
    public async Task Details_NotFound_Returns404()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetCatalogCourseQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCatalogCourseResult.Failure(GetCatalogCourseError.NotFound));

        var endpoint = Factory.Create<GetCatalogCourseEndpoint>(sender.Object);

        await endpoint.HandleAsync(new GetCatalogCourseRequest { Id = Guid.NewGuid() }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Details_UnexpectedError_Throws()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetCatalogCourseQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCatalogCourseResult.Failure((GetCatalogCourseError)999));

        var endpoint = Factory.Create<GetCatalogCourseEndpoint>(sender.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            endpoint.HandleAsync(new GetCatalogCourseRequest { Id = Guid.NewGuid() }, CancellationToken.None));
    }

    // 006 SC-002, FR-005, FR-007: no email, user ID, session description or live classroom ID.
    [Fact]
    public void Details_SerializedResponseHasOnlyPublicProperties()
    {
        var response = CatalogCourseDetailsResponse.From(new CatalogCourseDetails(
            Guid.NewGuid(),
            "Algebra",
            "Text",
            "Maria",
            Now,
            [new CatalogSession(Guid.NewGuid(), "Week 1", Now, Now.AddHours(1), CourseSessionStatus.Scheduled)]));

        var json = JsonSerializer.SerializeToNode(response, Json)!.AsObject();

        AssertProperties(DetailsProperties, json);
        AssertProperties(SessionProperties, json["sessions"]![0]!.AsObject());
    }

    private static void AssertProperties(string[] expected, JsonObject json) =>
        Assert.Equal(expected.Order(), json.Select(property => property.Key).Order());
}
