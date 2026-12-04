using System.Text.Json;
using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.UseCases.Commands.CreateCourse;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

public sealed class CreateCourseEndpointTests
{
    private static readonly JsonSerializerOptions WebJson =
        new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task HandleAsync_WhenCreateSucceeds_Returns201WithCourseAndLocation()
    {
        // Arrange
        var teacherId = Guid.NewGuid();
        var course = Course.Create(
            "C# Fundamentals",
            "Introduction to C#",
            teacherId,
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.Is<CreateCourseCommand>(command =>
                    command.Title == "C# Fundamentals" &&
                    command.Description == "Introduction to C#" &&
                    command.TeacherId == teacherId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCourseResult.Success(course));

        var (endpoint, body) = CreateEndpoint(sender.Object);

        var request = new CreateCourseRequest
        {
            Title = "C# Fundamentals",
            Description = "Introduction to C#",
            TeacherId = teacherId
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status201Created,
            endpoint.HttpContext.Response.StatusCode);

        Assert.Equal(
            $"/api/courses/{course.Id}",
            endpoint.HttpContext.Response.Headers.Location.ToString());

        body.Position = 0;

        var response = await JsonSerializer.DeserializeAsync<CreateCourseResponse>(
            body,
            WebJson,
            CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(course.Id, response.Id);
        Assert.Equal(course.Title, response.Title);
        Assert.Equal(course.Description, response.Description);
        Assert.Equal(teacherId, response.TeacherId);
        Assert.Equal("Draft", response.Status);
        Assert.Equal(course.CreatedAt, response.CreatedAt);
        Assert.Equal(course.UpdatedAt, response.UpdatedAt);
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsForbidden_Returns403Forbidden()
    {
        // Arrange
        var sender = SenderReturning(
            CreateCourseResult.Failure(CreateCourseError.Forbidden));

        var (endpoint, _) = CreateEndpoint(sender);

        // Act
        await endpoint.HandleAsync(
            new CreateCourseRequest { Title = "C# Fundamentals" },
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status403Forbidden,
            endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(
        CreateCourseError.TeacherRequired,
        "An administrator must specify a teacher.")]
    [InlineData(
        CreateCourseError.TeacherAssignmentNotAllowed,
        "Teachers cannot assign courses to other users.")]
    [InlineData(
        CreateCourseError.InvalidTeacher,
        "The assigned teacher does not exist, is inactive, or does not have the Teacher role.")]
    public async Task HandleAsync_WhenTeacherRuleFails_Returns400WithProblemDetails(
        CreateCourseError error,
        string expectedDetail)
    {
        // Arrange
        var sender = SenderReturning(CreateCourseResult.Failure(error));

        var (endpoint, body) = CreateEndpoint(sender);

        // Act
        await endpoint.HandleAsync(
            new CreateCourseRequest { Title = "C# Fundamentals" },
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status400BadRequest,
            endpoint.HttpContext.Response.StatusCode);

        Assert.StartsWith(
            "application/json",
            endpoint.HttpContext.Response.ContentType);

        body.Position = 0;

        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            body,
            cancellationToken: CancellationToken.None);

        Assert.NotNull(problem);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal("Course cannot be created.", problem.Title);
        Assert.Equal(expectedDetail, problem.Detail);
    }

    private static ISender SenderReturning(CreateCourseResult result)
    {
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<CreateCourseCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

        return sender.Object;
    }

    private static (CreateCourseEndpoint Endpoint, MemoryStream Body) CreateEndpoint(
        ISender sender)
    {
        var endpoint = Factory.Create<CreateCourseEndpoint>(sender);
        var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        return (endpoint, body);
    }
}
