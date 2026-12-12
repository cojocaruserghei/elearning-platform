using System.Text.Json;
using EducationPlatform.Api.Endpoints.AdminDashboard;
using EducationPlatform.Api.Endpoints.AdminDashboard.DTO;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Application.AdminDashboard.UseCases.Queries.GetCourseEnrollmentStats;
using EducationPlatform.Application.AdminDashboard;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Api.Endpoints.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.AdminDashboard;

public sealed class GetCourseEnrollmentStatsEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 30, 0, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_ReturnsTheContractShape()
    {
        var first = new TopCourseRow(Guid.NewGuid(), "Algebra", CourseStatus.Published, "Maria", 60);
        var second = new TopCourseRow(Guid.NewGuid(), "Biology", CourseStatus.Archived, "Ion", 3);
        Returns(GetCourseEnrollmentStatsResult.Success(CourseSizeGroups.Assign([60, 3, 0]), [first, second], Now));
        var endpoint = Create();

        await endpoint.HandleAsync(CancellationToken.None);

        var json = await ReadJsonAsync(endpoint);
        Assert.Equal(
            [
                """{"key":"none","minStudents":0,"maxStudents":0,"courseCount":1}""",
                """{"key":"small","minStudents":1,"maxStudents":10,"courseCount":1}""",
                """{"key":"medium","minStudents":11,"maxStudents":50,"courseCount":0}""",
                """{"key":"large","minStudents":51,"maxStudents":null,"courseCount":1}"""
            ],
            json.GetProperty("sizeGroups").EnumerateArray().Select(group => group.GetRawText()));

        var courses = json.GetProperty("topCourses").EnumerateArray().ToArray();
        Assert.Equal([1, 2], courses.Select(course => course.GetProperty("rank").GetInt32()));
        Assert.Equal(first.CourseId, courses[0].GetProperty("courseId").GetGuid());
        Assert.Equal("Algebra", courses[0].GetProperty("title").GetString());
        Assert.Equal("Maria", courses[0].GetProperty("teacherDisplayName").GetString());
        Assert.Equal(60, courses[0].GetProperty("enrolledStudents").GetInt32());
        Assert.Equal("Archived", courses[1].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        Returns(GetCourseEnrollmentStatsResult.Failure(GetCourseEnrollmentStatsError.Forbidden));
        var endpoint = Create();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_UnexpectedError_Throws()
    {
        Returns(GetCourseEnrollmentStatsResult.Failure((GetCourseEnrollmentStatsError)999));
        var endpoint = Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() => endpoint.HandleAsync(CancellationToken.None));
    }

    private void Returns(GetCourseEnrollmentStatsResult result) =>
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseEnrollmentStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private GetCourseEnrollmentStatsEndpoint Create()
    {
        var endpoint = Factory.Create<GetCourseEnrollmentStatsEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    private static async Task<JsonElement> ReadJsonAsync(GetCourseEnrollmentStatsEndpoint endpoint)
    {
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext);

        // The unit test host has no naming policy; the API writes camelCase (AdminDashboardEndpointsHttpTests).
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        return JsonSerializer.SerializeToElement(JsonSerializer.Deserialize<CourseEnrollmentStatsResponse>(body, json), json);
    }
}
