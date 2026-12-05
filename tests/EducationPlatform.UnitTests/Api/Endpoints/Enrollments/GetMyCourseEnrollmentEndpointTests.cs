using System.Text.Json;
using EducationPlatform.Api.Endpoints.Enrollments;
using EducationPlatform.Api.Endpoints.Enrollments.DTO;
using EducationPlatform.Application.Enrollments.UseCases.Queries.GetMyCourseEnrollment;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Enrollments;

public sealed class GetMyCourseEnrollmentEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Handle_EnrollmentFound_Returns200WithIt()
    {
        // Arrange
        var enrollment = Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Now.AddDays(-3));
        enrollment.Withdraw(Now);
        var endpoint = CreateEndpoint(GetMyCourseEnrollmentResult.Success(enrollment), out var body);

        // Act
        await endpoint.HandleAsync(new GetMyCourseEnrollmentRequest { Id = enrollment.CourseId }, CancellationToken.None);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<EnrollmentResponse>(
            body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(response);
        Assert.Equal(enrollment.Id, response.Id);
        Assert.Equal("Withdrawn", response.Status);
        Assert.Equal(Now, response.WithdrawnAt);
    }

    [Theory]
    [InlineData(GetMyCourseEnrollmentError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(GetMyCourseEnrollmentError.NotFound, StatusCodes.Status404NotFound)]
    public async Task Handle_Error_MapsToStatus(GetMyCourseEnrollmentError error, int expectedStatus)
    {
        // Arrange
        var endpoint = CreateEndpoint(GetMyCourseEnrollmentResult.Failure(error), out _);

        // Act
        await endpoint.HandleAsync(new GetMyCourseEnrollmentRequest { Id = Guid.NewGuid() }, CancellationToken.None);

        // Assert
        Assert.Equal(expectedStatus, endpoint.HttpContext.Response.StatusCode);
    }

    private static GetMyCourseEnrollmentEndpoint CreateEndpoint(GetMyCourseEnrollmentResult result, out MemoryStream body)
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(x => x.Send(It.IsAny<GetMyCourseEnrollmentQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        var endpoint = Factory.Create<GetMyCourseEnrollmentEndpoint>(sender.Object);
        body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;
        return endpoint;
    }
}
