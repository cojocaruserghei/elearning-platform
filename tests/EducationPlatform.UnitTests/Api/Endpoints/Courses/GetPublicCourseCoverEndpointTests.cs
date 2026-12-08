using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Common.Storage;
using EducationPlatform.Application.Courses.Covers;
using EducationPlatform.Application.Courses.Covers.UseCases.Queries.GetPublicCourseCover;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

/// <summary>019 contracts/course-cover-api.md, <c>GET /api/public/course-covers/{courseId}/{coverId}/{size}</c>.</summary>
public sealed class GetPublicCourseCoverEndpointTests
{
    private readonly Mock<ISender> sender = new();

    private GetPublicCourseCoverEndpoint Create()
    {
        var endpoint = Factory.Create<GetPublicCourseCoverEndpoint>(sender.Object, new CourseCoverOptions());
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }

    [Fact]
    public async Task ACurrentCover_IsStreamedAsCacheableWebp()
    {
        var request = new GetPublicCourseCoverRequest { CourseId = Guid.NewGuid(), CoverId = Guid.NewGuid(), Size = "banner" };
        sender
            .Setup(x => x.Send(
                new GetPublicCourseCoverQuery(request.CourseId, request.CoverId, "banner"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetPublicCourseCoverResult.Success(new MemoryStream([1, 2, 3]), CourseCoverSize.Banner));
        var endpoint = Create();

        await endpoint.HandleAsync(request, CancellationToken.None);

        var response = endpoint.HttpContext.Response;
        Assert.Equal(StatusCodes.Status200OK, response.StatusCode);
        Assert.Equal("image/webp", response.ContentType);
        Assert.Equal("public, max-age=86400, immutable", response.Headers.CacheControl.ToString());
        Assert.Equal($"\"{request.CoverId}-banner\"", response.Headers.ETag.ToString());
        Assert.Equal([1, 2, 3], ((MemoryStream)response.Body).ToArray());
    }

    [Fact]
    public async Task AnythingElse_Is404NoStore()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetPublicCourseCoverQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetPublicCourseCoverResult.Failure(GetPublicCourseCoverError.NotFound));
        var endpoint = Create();

        await endpoint.HandleAsync(
            new GetPublicCourseCoverRequest { CourseId = Guid.NewGuid(), CoverId = Guid.NewGuid(), Size = "card" },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("no-store", endpoint.HttpContext.Response.Headers.CacheControl.ToString());
    }
}
