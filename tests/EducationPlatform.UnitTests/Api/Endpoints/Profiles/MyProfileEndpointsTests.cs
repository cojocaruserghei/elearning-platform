using EducationPlatform.Api.Endpoints.Profiles;
using EducationPlatform.Api.Endpoints.Profiles.DTO;
using EducationPlatform.Application.Profiles.Models;
using EducationPlatform.Application.Profiles.UseCases.Commands.ChangeMyPassword;
using EducationPlatform.Application.Profiles.UseCases.Commands.RemoveMyAvatar;
using EducationPlatform.Application.Profiles.UseCases.Commands.UpdateMyProfile;
using EducationPlatform.Application.Profiles.UseCases.Commands.UploadMyAvatar;
using EducationPlatform.Application.Profiles.UseCases.Queries.GetMyProfile;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Application.Courses.Materials;
using EducationPlatform.UnitTests.Application.Identity;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;
using static EducationPlatform.UnitTests.Api.Endpoints.Profiles.ProfileEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Profiles;

/// <summary>contracts/profiles-api.md, the five <c>/api/me/*</c> endpoints.</summary>
public sealed class MyProfileEndpointsTests
{
    private static readonly UserProfile Profile = new(
        Guid.NewGuid(), "Ana Popescu", "ana@example.test", "users/a/avatars/1.webp", AvatarScanStatus.Pending,
        "Chemistry student.", "ro", new DateTimeOffset(2026, 11, 30, 20, 52, 28, TimeSpan.Zero), ["Student"], true);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task GetMyProfile_ReturnsTheContractShape()
    {
        sender.Setup(x => x.Send(It.IsAny<GetMyProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyProfileResult.Success(Profile, "https://storage.test/1.webp"));
        var endpoint = Create<GetMyProfileEndpoint>(sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        var body = await ReadJsonAsync(endpoint.HttpContext);
        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("ana@example.test", body.Prop("email").GetString());
        Assert.Equal("https://storage.test/1.webp", body.Prop("avatarUrl").GetString());
        Assert.Equal("Pending", body.Prop("avatarStatus").GetString());
        Assert.Equal("ro", body.Prop("preferredLanguage").GetString());
        Assert.Equal("Student", body.Prop("roles")[0].GetString());
        Assert.False(body.HasProp("avatarKey"));
    }

    [Fact]
    public async Task GetMyProfile_NotFound_Is404()
    {
        sender.Setup(x => x.Send(It.IsAny<GetMyProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetMyProfileResult.Failure(GetMyProfileError.NotFound));
        var endpoint = Create<GetMyProfileEndpoint>(sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task UpdateMyProfile_Success_Is204_AndSendsTheFields()
    {
        UpdateMyProfileCommand? sent = null;
        sender.Setup(x => x.Send(It.IsAny<UpdateMyProfileCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<UpdateMyProfileResult>, CancellationToken>((command, _) => sent = (UpdateMyProfileCommand)command)
            .ReturnsAsync(UpdateMyProfileResult.Success());
        var endpoint = Create<UpdateMyProfileEndpoint>(sender.Object);

        await endpoint.HandleAsync(new UpdateMyProfileRequest("Ana", "Bio", "ru"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(new UpdateMyProfileCommand("Ana", "Bio", "ru"), sent);
    }

    [Fact]
    public async Task UpdateMyProfile_NotFound_Is404()
    {
        sender.Setup(x => x.Send(It.IsAny<UpdateMyProfileCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UpdateMyProfileResult.Failure(UpdateMyProfileError.NotFound));
        var endpoint = Create<UpdateMyProfileEndpoint>(sender.Object);

        await endpoint.HandleAsync(new UpdateMyProfileRequest("Ana", null, null), CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task UploadMyAvatar_Success_Is202Pending()
    {
        UploadMyAvatarCommand? sent = null;
        sender.Setup(x => x.Send(It.IsAny<UploadMyAvatarCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<UploadMyAvatarResult>, CancellationToken>((command, _) => sent = (UploadMyAvatarCommand)command)
            .ReturnsAsync(UploadMyAvatarResult.Success());
        var endpoint = Create<UploadMyAvatarEndpoint>(sender.Object);

        await endpoint.HandleAsync(new UploadMyAvatarRequest { File = File("me.png") }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status202Accepted, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("Pending", (await ReadJsonAsync(endpoint.HttpContext)).Prop("avatarStatus").GetString());
        Assert.Equal("me.png", sent!.FileName);
        Assert.Equal(FileSamples.Png().Length, sent.Length);
    }

    [Theory]
    [InlineData(UploadMyAvatarError.EmptyFile, StatusCodes.Status400BadRequest)]
    [InlineData(UploadMyAvatarError.TooLarge, StatusCodes.Status400BadRequest)]
    [InlineData(UploadMyAvatarError.TypeNotAllowed, StatusCodes.Status400BadRequest)]
    [InlineData(UploadMyAvatarError.ContentMismatch, StatusCodes.Status400BadRequest)]
    [InlineData(UploadMyAvatarError.NotFound, StatusCodes.Status404NotFound)]
    public async Task UploadMyAvatar_Errors_MapToStatusAndCode(UploadMyAvatarError error, int status)
    {
        sender.Setup(x => x.Send(It.IsAny<UploadMyAvatarCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UploadMyAvatarResult.Failure(error));
        var endpoint = Create<UploadMyAvatarEndpoint>(sender.Object);

        await endpoint.HandleAsync(new UploadMyAvatarRequest { File = File("me.png") }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }

    [Fact]
    public async Task UploadMyAvatar_NoFile_Is400EmptyFile_WithoutSending()
    {
        var endpoint = Create<UploadMyAvatarEndpoint>(sender.Object);

        await endpoint.HandleAsync(new UploadMyAvatarRequest(), CancellationToken.None);

        Assert.Equal("EmptyFile", await ReadErrorAsync(endpoint.HttpContext));
        sender.VerifyNoOtherCalls();
    }

    [Fact]
    public void UploadMyAvatar_BodyLimit_Is2MegabytesPlusTheForm() =>
        Assert.Equal((2L * 1024 * 1024) + (64 * 1024), UploadMyAvatarEndpoint.MaxRequestBodyBytes);

    [Theory]
    [InlineData(UploadMyAvatarEndpoint.MaxRequestBodyBytes + 1, StatusCodes.Status413PayloadTooLarge, false)]
    [InlineData(UploadMyAvatarEndpoint.MaxRequestBodyBytes, StatusCodes.Status200OK, true)]
    public async Task UploadMyAvatar_OversizedBody_Gets413(long length, int status, bool reachesTheEndpoint)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.ContentLength = length;
        httpContext.Response.Body = new MemoryStream();
        var reached = false;

        await UploadMyAvatarEndpoint.RejectOversizedBodyAsync(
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

    [Theory]
    [InlineData(false, StatusCodes.Status204NoContent)]
    [InlineData(true, StatusCodes.Status404NotFound)]
    public async Task RemoveMyAvatar_MapsTheResult(bool notFound, int status)
    {
        sender.Setup(x => x.Send(It.IsAny<RemoveMyAvatarCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(notFound ? RemoveMyAvatarResult.Failure(RemoveMyAvatarError.NotFound) : RemoveMyAvatarResult.Success());
        var endpoint = Create<RemoveMyAvatarEndpoint>(sender.Object);

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task ChangeMyPassword_Success_Is204_AndSetsTheRefreshCookie()
    {
        sender.Setup(x => x.Send(It.IsAny<ChangeMyPasswordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ChangeMyPasswordResult.Success(IdentityTestData.Tokens));
        var endpoint = Create<ChangeMyPasswordEndpoint>(sender.Object);

        await endpoint.HandleAsync(new ChangeMyPasswordRequest("Old-Pass-1234", "New-Pass-5678"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
        var cookie = Assert.Single(endpoint.HttpContext.Response.Headers.SetCookie)!;
        Assert.StartsWith("ep_refresh_token=refresh-token;", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(ChangeMyPasswordError.WrongPassword, "currentPassword")]
    [InlineData(ChangeMyPasswordError.Rejected, "newPassword")]
    public async Task ChangeMyPassword_Refusals_Are400WithAFieldError(ChangeMyPasswordError error, string field)
    {
        sender.Setup(x => x.Send(It.IsAny<ChangeMyPasswordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ChangeMyPasswordResult.Failure(error, ["Too common."]));
        var endpoint = Create<ChangeMyPasswordEndpoint>(sender.Object);

        await endpoint.HandleAsync(new ChangeMyPasswordRequest("Old-Pass-1234", "New-Pass-5678"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        var body = await ReadJsonAsync(endpoint.HttpContext);
        Assert.True(body.Prop("errors").TryGetProperty(field, out _));
        Assert.Equal(error.ToString(), body.GetProperty("error").GetString());
        Assert.Equal(0, endpoint.HttpContext.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public async Task ChangeMyPassword_NotFound_Is404()
    {
        sender.Setup(x => x.Send(It.IsAny<ChangeMyPasswordCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ChangeMyPasswordResult.Failure(ChangeMyPasswordError.NotFound));
        var endpoint = Create<ChangeMyPasswordEndpoint>(sender.Object);

        await endpoint.HandleAsync(new ChangeMyPasswordRequest("a", "b"), CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public void ChangeMyPasswordRequest_NeverPrintsThePasswords() =>
        Assert.DoesNotContain("Old-Pass", new ChangeMyPasswordRequest("Old-Pass-1234", "x").ToString(), StringComparison.Ordinal);

    private static FormFile File(string name)
    {
        var bytes = FileSamples.Png();
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name);
    }
}
