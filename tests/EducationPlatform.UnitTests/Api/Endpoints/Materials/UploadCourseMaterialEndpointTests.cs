using EducationPlatform.Api.Endpoints.Materials;
using EducationPlatform.Api.Endpoints.Materials.DTO;
using EducationPlatform.Application.Courses.Materials.UseCases.Commands.UploadCourseMaterial;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Materials;

/// <summary>contracts/materials-api.md, <c>POST /api/courses/{courseId}/materials</c>.</summary>
public sealed class UploadCourseMaterialEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();
    private UploadCourseMaterialCommand? sent;

    [Fact]
    public async Task Success_Returns201WithLocationAndThePendingMaterial()
    {
        var material = ContentTestKit.Material(courseId, ScanStatus.Pending, title: "Week 1");
        Returns(UploadCourseMaterialResult.Success(material));

        var endpoint = await SendAsync(new UploadCourseMaterialRequest
        {
            File = File("week1.pdf"),
            Title = "Week 1",
            Description = "Slides"
        });

        Assert.Equal(StatusCodes.Status201Created, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(
            $"/api/courses/{courseId}/materials/{material.Id}",
            endpoint.HttpContext.Response.Headers.Location.ToString());

        var response = await ReadAsync<MaterialResponse>(endpoint.HttpContext);
        Assert.Equal(material.Id, response.Id);
        Assert.Equal("Pending", response.ScanStatus);
        Assert.Equal("week1.pdf", response.FileName);

        Assert.NotNull(sent);
        Assert.Equal(courseId, sent.CourseId);
        Assert.Equal("week1.pdf", sent.FileName);
        Assert.Equal("Week 1", sent.Title);
        Assert.Equal("Slides", sent.Description);
        Assert.Equal(FileSamples.Pdf().Length, sent.Length);
    }

    [Fact]
    public async Task UploaderIsNotReturned()
    {
        Returns(UploadCourseMaterialResult.Success(ContentTestKit.Material(courseId, ScanStatus.Pending)));

        var endpoint = await SendAsync(new UploadCourseMaterialRequest { File = File("a.pdf") });

        Assert.False((await ReadJsonAsync(endpoint.HttpContext)).TryGetProperty("uploadedById", out _));
    }

    [Theory]
    [InlineData(UploadCourseMaterialError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(UploadCourseMaterialError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(UploadCourseMaterialError.CourseArchived, StatusCodes.Status409Conflict)]
    [InlineData(UploadCourseMaterialError.TooLarge, StatusCodes.Status400BadRequest)]
    [InlineData(UploadCourseMaterialError.EmptyFile, StatusCodes.Status400BadRequest)]
    [InlineData(UploadCourseMaterialError.ExtensionNotAllowed, StatusCodes.Status400BadRequest)]
    [InlineData(UploadCourseMaterialError.ContentMismatch, StatusCodes.Status400BadRequest)]
    public async Task Error_MapsToStatusAndErrorCode(UploadCourseMaterialError error, int status)
    {
        Returns(UploadCourseMaterialResult.Failure(error));

        var endpoint = await SendAsync(new UploadCourseMaterialRequest { File = File("a.pdf") });

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }

    [Fact]
    public async Task QuotaExceeded_Returns409WithTheQuotaInBytes()
    {
        Returns(UploadCourseMaterialResult.QuotaExceeded(new MaterialQuota(1000, 990)));

        var endpoint = await SendAsync(new UploadCourseMaterialRequest { File = File("a.pdf") });

        Assert.Equal(StatusCodes.Status409Conflict, endpoint.HttpContext.Response.StatusCode);
        var body = await ReadJsonAsync(endpoint.HttpContext);
        Assert.Equal("QuotaExceeded", body.GetProperty("error").GetString());
        Assert.Equal(1000, body.GetProperty("quotaBytes").GetInt64());
        Assert.Equal(990, body.GetProperty("usedBytes").GetInt64());
        Assert.Equal(10, body.GetProperty("remainingBytes").GetInt64());
    }

    [Fact]
    public async Task NoFile_Returns400EmptyFile_WithoutSending()
    {
        var endpoint = await SendAsync(new UploadCourseMaterialRequest());

        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("EmptyFile", await ReadErrorAsync(endpoint.HttpContext));
        sender.VerifyNoOtherCalls();
    }

    [Fact]
    public void BodyLimit_Is25MegabytesPlusTheFormParts() =>
        Assert.Equal((25L * 1024 * 1024) + (64 * 1024), UploadCourseMaterialEndpoint.MaxRequestBodyBytes);

    [Theory]
    [InlineData(UploadCourseMaterialEndpoint.MaxRequestBodyBytes + 1, StatusCodes.Status413PayloadTooLarge, false)]
    [InlineData(UploadCourseMaterialEndpoint.MaxRequestBodyBytes, StatusCodes.Status200OK, true)]
    public async Task OversizedBody_Gets413BeforeTheFormIsRead(long length, int status, bool reachesTheEndpoint)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.ContentLength = length;
        httpContext.Response.Body = new MemoryStream();
        var reached = false;

        await UploadCourseMaterialEndpoint.RejectOversizedBodyAsync(
            new DefaultEndpointFilterInvocationContext(httpContext),
            _ =>
            {
                reached = true;
                return ValueTask.FromResult<object?>(null);
            });

        Assert.Equal(status, httpContext.Response.StatusCode);
        Assert.Equal(reachesTheEndpoint, reached);
        if (!reachesTheEndpoint)
        {
            Assert.Equal("PayloadTooLarge", await ReadErrorAsync(httpContext));
        }
    }

    private void Returns(UploadCourseMaterialResult result) =>
        sender
            .Setup(x => x.Send(It.IsAny<UploadCourseMaterialCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<UploadCourseMaterialResult>, CancellationToken>((command, _) => sent = (UploadCourseMaterialCommand)command)
            .ReturnsAsync(result);

    private async Task<UploadCourseMaterialEndpoint> SendAsync(UploadCourseMaterialRequest request)
    {
        var endpoint = Create<UploadCourseMaterialEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(request, CancellationToken.None);
        return endpoint;
    }

    private static FormFile File(string name)
    {
        var bytes = FileSamples.Pdf();
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name);
    }
}
