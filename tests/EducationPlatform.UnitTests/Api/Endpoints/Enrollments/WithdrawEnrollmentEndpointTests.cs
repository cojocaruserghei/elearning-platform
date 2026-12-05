using EducationPlatform.Api.Endpoints.Enrollments;
using EducationPlatform.Application.Enrollments.UseCases.Commands.WithdrawEnrollment;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Text.Json;
using ProblemDetails = FastEndpoints.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.Enrollments;

public sealed class WithdrawEnrollmentEndpointTests
{
    [Fact]
    public async Task Handle_StudentSuccessfullyWithdraws_ReturnsNoContent()
    {
        var courseId = Guid.NewGuid();

        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(
                It.IsAny<WithdrawEnrollmentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(WithdrawEnrollmentResult.Success(
                EducationPlatform.Domain.Entities.Enrollment.Create(
                    courseId,
                    Guid.NewGuid(),
                    DateTimeOffset.UtcNow)));

        var endpoint = Factory.Create<WithdrawEnrollmentEndpoint>(sender.Object);

        endpoint.HttpContext.Request.RouteValues["id"] = courseId;

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(
            StatusCodes.Status204NoContent,
            endpoint.HttpContext.Response.StatusCode);

        sender.Verify(
            x => x.Send(
                It.Is<WithdrawEnrollmentCommand>(
                    command => command.CourseId == courseId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_UserIsForbidden_ReturnsForbidden()
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(
                It.IsAny<WithdrawEnrollmentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                WithdrawEnrollmentResult.Failure(
                    WithdrawEnrollmentError.Forbidden));

        var endpoint = Factory.Create<WithdrawEnrollmentEndpoint>(sender.Object);

        endpoint.HttpContext.Request.RouteValues["id"] = Guid.NewGuid();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_EnrollmentDoesNotExist_ReturnsNotFound()
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(
                It.IsAny<WithdrawEnrollmentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                WithdrawEnrollmentResult.Failure(
                    WithdrawEnrollmentError.NotFound));

        var endpoint = Factory.Create<WithdrawEnrollmentEndpoint>(sender.Object);

        endpoint.HttpContext.Request.RouteValues["id"] = Guid.NewGuid();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(
            StatusCodes.Status404NotFound,
            endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Handle_CourseArchived_ReturnsConflictWithProblemDetails()
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(
                It.IsAny<WithdrawEnrollmentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                WithdrawEnrollmentResult.Failure(
                    WithdrawEnrollmentError.CourseArchived));

        var endpoint = Factory.Create<WithdrawEnrollmentEndpoint>(sender.Object);

        endpoint.HttpContext.Request.RouteValues["id"] = Guid.NewGuid();

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            endpoint.HttpContext.Response.StatusCode);

        responseBody.Position = 0;

        using var document = await JsonDocument.ParseAsync(responseBody);
        var root = document.RootElement;

        Assert.Equal(
            StatusCodes.Status409Conflict,
            root.GetProperty("status").GetInt32());

        Assert.Equal(
            "Course is archived.",
            root.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Handle_EnrollmentAlreadyWithdrawn_ReturnsConflict()
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(
                It.IsAny<WithdrawEnrollmentCommand>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                WithdrawEnrollmentResult.Failure(
                    WithdrawEnrollmentError.AlreadyWithdrawn));

        var endpoint = Factory.Create<WithdrawEnrollmentEndpoint>(sender.Object);

        endpoint.HttpContext.Request.RouteValues["id"] = Guid.NewGuid();

        using var responseBody = new MemoryStream();
        endpoint.HttpContext.Response.Body = responseBody;

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            endpoint.HttpContext.Response.StatusCode);

        responseBody.Position = 0;

        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            responseBody,
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            CancellationToken.None);

        Assert.NotNull(problem);

        responseBody.Position = 0;

        using var document = await JsonDocument.ParseAsync(responseBody);
        var root = document.RootElement;

        Assert.Equal(
            StatusCodes.Status409Conflict,
            root.GetProperty("status").GetInt32());

        Assert.Equal(
            "Enrollment already withdrawn.",
            root.GetProperty("title").GetString());

        Assert.Equal(
            "You have already withdrawn from this course.",
            root.GetProperty("detail").GetString());
    }
}
