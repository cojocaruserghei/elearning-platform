using System.Text.Json;
using EducationPlatform.Api.Endpoints.Dev;
using EducationPlatform.Api.Endpoints.Dev.DTO;
using EducationPlatform.Application.Common.Email.UseCases.Commands.QueueTestEmail;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.Dev;

public sealed class QueueTestEmailEndpointTests
{
    [Fact]
    public async Task Handle_Queued_Returns202WithTheEmailId()
    {
        var emailId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender
            .Setup(s => s.Send(
                It.Is<QueueTestEmailCommand>(c => c.To == "ana@example.com" && c.Language == "ru"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(QueueTestEmailResult.Success(emailId));

        var endpoint = Factory.Create<QueueTestEmailEndpoint>(sender.Object);
        using var body = new MemoryStream();
        endpoint.HttpContext.Response.Body = body;

        await endpoint.HandleAsync(new QueueTestEmailRequest { To = "ana@example.com", Language = "ru" }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status202Accepted, endpoint.HttpContext.Response.StatusCode);
        body.Position = 0;
        var response = await JsonSerializer.DeserializeAsync<QueueTestEmailResponse>(
            body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(emailId, response!.EmailId);
    }

    [Fact]
    public async Task Handle_Forbidden_Returns403()
    {
        var sender = new Mock<ISender>();
        sender
            .Setup(s => s.Send(It.IsAny<QueueTestEmailCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(QueueTestEmailResult.Failure(QueueTestEmailError.Forbidden));

        var endpoint = Factory.Create<QueueTestEmailEndpoint>(sender.Object);

        await endpoint.HandleAsync(new QueueTestEmailRequest { To = "ana@example.com" }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, endpoint.HttpContext.Response.StatusCode);
    }
}
