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

/// <summary>contracts/materials-api.md, <c>GET /api/courses/{courseId}/materials</c>.</summary>
public sealed class GetCourseMaterialsEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid materialId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task List_Staff_ReturnsMaterialsAndUsage()
    {
        var material = ContentTestKit.Material(courseId, ScanStatus.Infected);
        sender
            .Setup(x => x.Send(new GetCourseMaterialsQuery(courseId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseMaterialsResult.Success([material], new MaterialUsage(1000, 5000)));

        var endpoint = Create<GetCourseMaterialsEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await ReadAsync<GetCourseMaterialsResponse>(endpoint.HttpContext);
        var item = Assert.Single(body.Materials);
        Assert.Equal(material.Id, item.Id);
        Assert.Equal("Infected", item.ScanStatus);
        Assert.Equal(new MaterialUsageResponse(1000, 5000), body.Usage);
    }

    [Fact]
    public async Task List_Student_HasNullUsage()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseMaterialsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseMaterialsResult.Success([], null));

        var endpoint = Create<GetCourseMaterialsEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(CancellationToken.None);

        var body = await ReadAsync<GetCourseMaterialsResponse>(endpoint.HttpContext);
        Assert.Empty(body.Materials);
        Assert.Null(body.Usage);
    }

    [Fact]
    public async Task List_NotFound_Returns404()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseMaterialsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseMaterialsResult.Failure(GetCourseMaterialsError.NotFound));

        var endpoint = Create<GetCourseMaterialsEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("NotFound", await ReadErrorAsync(endpoint.HttpContext));
    }
}
