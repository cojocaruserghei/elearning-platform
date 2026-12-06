using EducationPlatform.Api.Endpoints.Recordings;
using EducationPlatform.Application.Recordings.UseCases.Commands.DeleteRecording;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Recordings;

/// <summary>contracts/recordings-api.md: <c>DELETE /api/recordings/{recordingId}</c>.</summary>
public sealed class DeleteRecordingEndpointTests
{
    private readonly Guid recordingId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public void IsAdminOnly()
    {
        var endpoint = Factory.Create<DeleteRecordingEndpoint>(sender.Object);
        endpoint.Configure();

        Assert.Contains("AdminOnly", endpoint.Definition.PreBuiltUserPolicies ?? []);
    }

    [Theory]
    [InlineData(null, StatusCodes.Status204NoContent)]
    [InlineData(DeleteRecordingError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(DeleteRecordingError.RecordingInProgress, StatusCodes.Status409Conflict)]
    [InlineData(DeleteRecordingError.ConcurrentChange, StatusCodes.Status409Conflict)]
    public async Task MapsTheResult(DeleteRecordingError? error, int status)
    {
        sender
            .Setup(x => x.Send(new DeleteRecordingCommand(recordingId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(error is null ? DeleteRecordingResult.Success() : DeleteRecordingResult.Failure(error.Value));

        var endpoint = Factory.Create<DeleteRecordingEndpoint>(sender.Object);
        endpoint.HttpContext.Request.RouteValues["RecordingId"] = recordingId;
        endpoint.HttpContext.Response.Body = new MemoryStream();
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }
}
