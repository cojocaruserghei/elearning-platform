using System.Text.Json;
using EducationPlatform.Api.Endpoints.CourseInvitations;
using EducationPlatform.Api.Endpoints.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetInvitationPreview;
using EducationPlatform.UnitTests.Api.Endpoints.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseInvitations;

public sealed class GetInvitationPreviewEndpointTests
{
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Handle_Found_ReturnsThePreview()
    {
        var courseId = Guid.NewGuid();
        sender
            .Setup(x => x.Send(new GetInvitationPreviewQuery("tok"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetInvitationPreviewResult.Success(
                new InvitationPreview(courseId, "Algebra", "Ion Teacher", true, "email")));
        var endpoint = Create();

        await endpoint.HandleAsync(new GetInvitationPreviewRequest { Token = "tok" }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext);
        var response = JsonSerializer.Deserialize<InvitationPreviewResponse>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(new InvitationPreviewResponse(courseId, "Algebra", "Ion Teacher", true, "email"), response);
    }

    [Fact]
    public async Task Handle_NotFound_Returns404()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetInvitationPreviewQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetInvitationPreviewResult.Failure(GetInvitationPreviewError.NotFound));
        var endpoint = Create();

        await endpoint.HandleAsync(new GetInvitationPreviewRequest { Token = "x" }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
    }

    // The contract: camelCase names, and nothing about the recipient.
    [Fact]
    public void Response_HasOnlyTheContractFields()
    {
        var json = JsonSerializer.SerializeToElement(
            new InvitationPreviewResponse(Guid.NewGuid(), "Algebra", "Ion", false, "student"),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal(
            ["courseId", "courseTitle", "teacherDisplayName", "isUsable", "kind"],
            json.EnumerateObject().Select(p => p.Name));
    }

    private GetInvitationPreviewEndpoint Create()
    {
        var endpoint = Factory.Create<GetInvitationPreviewEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }
}
