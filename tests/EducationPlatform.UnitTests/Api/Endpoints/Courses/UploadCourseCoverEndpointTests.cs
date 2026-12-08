using EducationPlatform.Api.Endpoints.Courses;
using EducationPlatform.Api.Endpoints.Courses.DTO;
using EducationPlatform.Application.Courses.Covers.UseCases.Commands.UploadCourseCover;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;
using static EducationPlatform.UnitTests.Api.Endpoints.Profiles.ProfileEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Courses;

/// <summary>019 contracts/course-cover-api.md, <c>PUT /api/courses/{id}/cover</c>.</summary>
public sealed class UploadCourseCoverEndpointTests
{
    private readonly Mock<ISender> sender = new();

    private static UploadCourseCoverRequest Request(IFormFile? file = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            File = file ?? Png(),
            CropX = 10,
            CropY = 20,
            CropWidth = 1280,
            CropHeight = 720
        };

    [Fact]
    public async Task Success_Is202Scanning_AndSendsTheFileAndTheCrop()
    {
        UploadCourseCoverCommand? sent = null;
        sender.Setup(x => x.Send(It.IsAny<UploadCourseCoverCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<UploadCourseCoverResult>, CancellationToken>((command, _) => sent = (UploadCourseCoverCommand)command)
            .ReturnsAsync(UploadCourseCoverResult.Success());
        var endpoint = Create<UploadCourseCoverEndpoint>(sender.Object);
        var request = Request();

        await endpoint.HandleAsync(request, CancellationToken.None);

        Assert.Equal(StatusCodes.Status202Accepted, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("Scanning", (await ReadJsonAsync(endpoint.HttpContext)).Prop("coverUploadStatus").GetString());
        Assert.Equal(request.Id, sent!.CourseId);
        Assert.Equal(FileSamples.Png().Length, sent.Length);
        Assert.Equal((10, 20, 1280, 720), (sent.CropX, sent.CropY, sent.CropWidth, sent.CropHeight));
    }

    [Theory]
    [InlineData(UploadCourseCoverError.EmptyFile, StatusCodes.Status400BadRequest)]
    [InlineData(UploadCourseCoverError.UnsupportedType, StatusCodes.Status400BadRequest)]
    [InlineData(UploadCourseCoverError.InvalidCrop, StatusCodes.Status400BadRequest)]
    [InlineData(UploadCourseCoverError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(UploadCourseCoverError.NotFound, StatusCodes.Status404NotFound)]
    public async Task Errors_MapToTheirStatus(UploadCourseCoverError error, int status)
    {
        sender.Setup(x => x.Send(It.IsAny<UploadCourseCoverCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UploadCourseCoverResult.Failure(error));
        var endpoint = Create<UploadCourseCoverEndpoint>(sender.Object);

        await endpoint.HandleAsync(Request(), CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        if (status == StatusCodes.Status400BadRequest)
        {
            Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
        }
    }

    [Fact]
    public async Task NoFile_Is400EmptyFile_WithoutSending()
    {
        var endpoint = Create<UploadCourseCoverEndpoint>(sender.Object);

        await endpoint.HandleAsync(new UploadCourseCoverRequest { Id = Guid.NewGuid() }, CancellationToken.None);

        Assert.Equal("EmptyFile", await ReadErrorAsync(endpoint.HttpContext));
        sender.VerifyNoOtherCalls();
    }

    [Fact]
    public void BodyLimit_Is5MegabytesPlusTheForm() =>
        Assert.Equal((5L * 1024 * 1024) + (64 * 1024), UploadCourseCoverEndpoint.MaxRequestBodyBytes);

    [Theory]
    [InlineData(UploadCourseCoverEndpoint.MaxRequestBodyBytes + 1, StatusCodes.Status413PayloadTooLarge, false)]
    [InlineData(UploadCourseCoverEndpoint.MaxRequestBodyBytes, StatusCodes.Status200OK, true)]
    public async Task OversizedBody_Gets413(long length, int status, bool reachesTheEndpoint)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.ContentLength = length;
        httpContext.Response.Body = new MemoryStream();
        var reached = false;

        await UploadCourseCoverEndpoint.RejectOversizedBodyAsync(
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

    private static FormFile Png()
    {
        var bytes = FileSamples.Png();
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "cover.png");
    }
}
