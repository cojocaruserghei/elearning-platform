using EducationPlatform.Api.Endpoints.Recordings;
using EducationPlatform.Application.Recordings.UseCases.Commands.HandleLiveKitWebhook;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Recordings;

/// <summary>contracts/livekit-webhook.md, <c>POST /api/webhooks/livekit</c>.</summary>
public sealed class LiveKitWebhookEndpointTests
{
    private static readonly byte[] Body = "{\"event\":\"egress_ended\"}"u8.ToArray();

    private readonly Mock<ISender> sender = new();
    private HandleLiveKitWebhookCommand? sent;

    [Fact]
    public async Task Success_SendsTheRawBodyAndHeader_Returns200()
    {
        Arrange(HandleLiveKitWebhookResult.Success());

        var endpoint = await RunAsync(Body, "signed-jwt");

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.NotNull(sent);
        Assert.Equal(Body, sent.Body);
        Assert.Equal("signed-jwt", sent.Authorization);
    }

    [Fact]
    public async Task MissingHeader_SendsNull()
    {
        Arrange(HandleLiveKitWebhookResult.Failure(HandleLiveKitWebhookError.InvalidSignature));

        var endpoint = await RunAsync(Body, null);

        Assert.Null(sent!.Authorization);
        Assert.Equal(StatusCodes.Status401Unauthorized, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(HandleLiveKitWebhookError.InvalidSignature, StatusCodes.Status401Unauthorized)]
    [InlineData(HandleLiveKitWebhookError.ConcurrentChange, StatusCodes.Status500InternalServerError)]
    public async Task Error_MapsToStatus(HandleLiveKitWebhookError error, int status)
    {
        Arrange(HandleLiveKitWebhookResult.Failure(error));

        var endpoint = await RunAsync(Body, "signed-jwt");

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task BodyTooLarge_Returns413WithoutSending()
    {
        var endpoint = await RunAsync(new byte[LiveKitWebhookEndpoint.MaxBodyBytes + 1], "signed-jwt");

        Assert.Equal(StatusCodes.Status413PayloadTooLarge, endpoint.HttpContext.Response.StatusCode);
        sender.VerifyNoOtherCalls();
    }

    private void Arrange(HandleLiveKitWebhookResult result) =>
        sender
            .Setup(x => x.Send(It.IsAny<HandleLiveKitWebhookCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<HandleLiveKitWebhookResult>, CancellationToken>((command, _) => sent = (HandleLiveKitWebhookCommand)command)
            .ReturnsAsync(result);

    private async Task<LiveKitWebhookEndpoint> RunAsync(byte[] body, string? authorization)
    {
        var endpoint = Factory.Create<LiveKitWebhookEndpoint>(sender.Object);
        endpoint.HttpContext.Request.Body = new MemoryStream(body);
        endpoint.HttpContext.Request.ContentType = "application/webhook+json";
        if (authorization is not null)
        {
            endpoint.HttpContext.Request.Headers.Authorization = authorization;
        }

        endpoint.HttpContext.Response.Body = new MemoryStream();
        await endpoint.HandleAsync(CancellationToken.None);
        return endpoint;
    }
}
