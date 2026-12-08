using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.Covers.UseCases.Commands.RemoveCourseCover;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Profiles.ProfileEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

/// <summary>019 contracts/course-cover-api.md, <c>DELETE /api/courses/{id}/cover</c>.</summary>
public sealed class RemoveCourseCoverEndpointTests
{
    [Theory]
    [InlineData(null, StatusCodes.Status204NoContent)]
    [InlineData(RemoveCourseCoverError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(RemoveCourseCoverError.NotFound, StatusCodes.Status404NotFound)]
    public async Task MapsTheResult(RemoveCourseCoverError? error, int status)
    {
        var courseId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(x => x.Send(new RemoveCourseCoverCommand(courseId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(error is { } e ? RemoveCourseCoverResult.Failure(e) : RemoveCourseCoverResult.Success());
        var endpoint = Create<RemoveCourseCoverEndpoint>(sender.Object);

        await endpoint.HandleAsync(new RemoveCourseCoverRequest { Id = courseId }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }
}
