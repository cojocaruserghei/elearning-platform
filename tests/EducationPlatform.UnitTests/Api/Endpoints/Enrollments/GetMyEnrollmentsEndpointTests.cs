using System.Text.Json;
using EducationPlatform.Api.Endpoints.Enrollments;
using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyEnrollments;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Enrollments;

public sealed class GetMyEnrollmentsEndpointTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_StudentHasEnrollments_ReturnsPaginatedResults()
    {
        // Arrange
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        var enrollment = Enrollment.Create(
            courseId,
            studentId,
            Now);

        var items = new List<EnrollmentWithCourse>
        {
            new(
                enrollment,
                "C# Fundamentals",
                "Learn the fundamentals of C#.",
                CourseStatus.Archived)
        };

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<GetMyEnrollmentsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyEnrollmentsResult.Success(
                items,
                21,
                2,
                10));

        var endpoint = Factory.Create<GetMyEnrollmentsEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        var request = new GetMyEnrollmentsRequest
        {
            PageNumber = 2,
            PageSize = 10
        };

        // Act
        await endpoint.HandleAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status200OK,
            endpoint.HttpContext.Response.StatusCode);

        responseBody.Position = 0;

        var response =
            await JsonSerializer.DeserializeAsync<GetMyEnrollmentsResponse>(
                responseBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web),
                cancellationToken: CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(21, response.TotalCount);
        Assert.Equal(2, response.PageNumber);
        Assert.Equal(10, response.PageSize);
        Assert.Equal(3, response.TotalPages);

        var item = Assert.Single(response.Items);

        Assert.Equal(enrollment.Id, item.Id);
        Assert.Equal(courseId, item.CourseId);
        Assert.Equal(EnrollmentStatus.Active.ToString(), item.Status);
        Assert.Equal(Now, item.EnrolledAt);
        Assert.Null(item.WithdrawnAt);
        Assert.Equal("C# Fundamentals", item.CourseTitle);
        Assert.Equal(
            "Learn the fundamentals of C#.",
            item.CourseDescription);
        Assert.Equal("Archived", item.CourseStatus);

        sender.Verify(
            x => x.Send(
                It.Is<GetMyEnrollmentsQuery>(
                    query =>
                        query.PageNumber == 2 &&
                        query.PageSize == 10),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_StudentHasWithdrawnEnrollment_ReturnsWithdrawalDate()
    {
        // Arrange
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();

        var enrollment = Enrollment.Create(
            courseId,
            studentId,
            Now);

        var withdrawnAt = Now.AddDays(2);
        enrollment.Withdraw(withdrawnAt);

        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<GetMyEnrollmentsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyEnrollmentsResult.Success(
                new List<EnrollmentWithCourse>
                {
                    new(enrollment, "C# Fundamentals", null, CourseStatus.Published)
                },
                1,
                1,
                20));

        var endpoint = Factory.Create<GetMyEnrollmentsEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(
            new GetMyEnrollmentsRequest(),
            CancellationToken.None);

        // Assert
        responseBody.Position = 0;

        var response =
            await JsonSerializer.DeserializeAsync<GetMyEnrollmentsResponse>(
                responseBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web),
                cancellationToken: CancellationToken.None);

        Assert.NotNull(response);

        var item = Assert.Single(response.Items);

        Assert.Equal(
            EnrollmentStatus.Withdrawn.ToString(),
            item.Status);

        Assert.Equal(withdrawnAt, item.WithdrawnAt);
        Assert.Null(item.CourseDescription);
    }

    [Fact]
    public async Task Handle_UserIsNotStudent_ReturnsForbidden()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<GetMyEnrollmentsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyEnrollmentsResult.Failure(
                GetMyEnrollmentsError.Forbidden));

        var endpoint = Factory.Create<GetMyEnrollmentsEndpoint>(
            sender.Object);

        // Act
        await endpoint.HandleAsync(
            new GetMyEnrollmentsRequest(),
            CancellationToken.None);

        // Assert
        Assert.Equal(
            StatusCodes.Status403Forbidden,
            endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_StudentHasNoEnrollments_ReturnsEmptyResult()
    {
        // Arrange
        var sender = new Mock<ISender>();

        sender
            .Setup(x => x.Send(
                It.IsAny<GetMyEnrollmentsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyEnrollmentsResult.Success(
                Array.Empty<EnrollmentWithCourse>(),
                0,
                1,
                20));

        var endpoint = Factory.Create<GetMyEnrollmentsEndpoint>(
            sender.Object);

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        // Act
        await endpoint.HandleAsync(
            new GetMyEnrollmentsRequest(),
            CancellationToken.None);

        // Assert
        responseBody.Position = 0;

        var response =
            await JsonSerializer.DeserializeAsync<GetMyEnrollmentsResponse>(
                responseBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web),
                cancellationToken: CancellationToken.None);

        Assert.NotNull(response);
        Assert.Empty(response.Items);
        Assert.Equal(0, response.TotalCount);
        Assert.Equal(0, response.TotalPages);
    }
}
