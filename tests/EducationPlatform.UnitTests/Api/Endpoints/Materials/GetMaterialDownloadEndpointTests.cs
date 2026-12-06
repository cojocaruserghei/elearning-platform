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

/// <summary>contracts/materials-api.md, <c>GET .../materials/{materialId}/download</c>.</summary>
public sealed class GetMaterialDownloadEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid materialId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Download_ReturnsUrlAndExpiry()
    {
        var expiresAt = ContentTestKit.Now.AddMinutes(5);
        sender
            .Setup(x => x.Send(new GetMaterialDownloadQuery(courseId, materialId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMaterialDownloadResult.Success(new SignedUrl(new Uri("https://files.test/a?sig=1"), expiresAt)));

        var endpoint = Create<GetMaterialDownloadEndpoint>(sender.Object, courseId, materialId);
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await ReadAsync<MaterialDownloadResponse>(endpoint.HttpContext);
        Assert.Equal("https://files.test/a?sig=1", body.Url);
        Assert.Equal(expiresAt, body.ExpiresAt);
    }

    [Fact]
    public async Task Download_KeepsTheSignedQueryEscaped()
    {
        const string signed =
            "http://localhost:9000/b/k?response-content-disposition=attachment%3B%20filename%3D%22Week%201.pdf%22&X-Amz-Signature=abc";
        sender
            .Setup(x => x.Send(It.IsAny<GetMaterialDownloadQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMaterialDownloadResult.Success(new SignedUrl(new Uri(signed), ContentTestKit.Now)));

        var endpoint = Create<GetMaterialDownloadEndpoint>(sender.Object, courseId, materialId);
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(signed, (await ReadAsync<MaterialDownloadResponse>(endpoint.HttpContext)).Url);
    }

    [Theory]
    [InlineData(GetMaterialDownloadError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(GetMaterialDownloadError.NotAvailable, StatusCodes.Status409Conflict)]
    public async Task Download_Error_MapsToStatusAndCode(GetMaterialDownloadError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetMaterialDownloadQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMaterialDownloadResult.Failure(error));

        var endpoint = Create<GetMaterialDownloadEndpoint>(sender.Object, courseId, materialId);
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }
}
