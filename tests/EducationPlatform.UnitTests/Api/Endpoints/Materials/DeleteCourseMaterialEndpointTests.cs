using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Api.Endpoints.Materials.DTO;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Materials.UseCases.Commands.DeleteCourseMaterial;
using EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetCourseMaterials;
using EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetMaterialDownload;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Materials;

/// <summary>contracts/materials-api.md, <c>DELETE /api/courses/{courseId}/materials/{materialId}</c>.</summary>
public sealed class DeleteCourseMaterialEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid materialId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Delete_Success_Returns204()
    {
        sender
            .Setup(x => x.Send(new DeleteCourseMaterialCommand(courseId, materialId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteCourseMaterialResult.Success());

        var endpoint = Create<DeleteCourseMaterialEndpoint>(sender.Object, courseId, materialId);
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(DeleteCourseMaterialError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(DeleteCourseMaterialError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(DeleteCourseMaterialError.CourseArchived, StatusCodes.Status409Conflict)]
    public async Task Delete_Error_MapsToStatusAndCode(DeleteCourseMaterialError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<DeleteCourseMaterialCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteCourseMaterialResult.Failure(error));

        var endpoint = Create<DeleteCourseMaterialEndpoint>(sender.Object, courseId, materialId);
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }
}
