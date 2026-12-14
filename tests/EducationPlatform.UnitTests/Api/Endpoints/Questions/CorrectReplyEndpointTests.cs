using EducationPlatform.Api.Endpoints.Questions;
using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.CorrectReply;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>029 contracts/questions-api.md section 6.</summary>
public sealed class CorrectReplyEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid questionId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Success_Returns200WithTheMessage()
    {
        var reply = QuestionEndpointData.Reply(QuestionEndpointData.Item(courseId));
        reply.Message.Correct("Corrected.", QuestionEndpointData.Now.AddMinutes(9));
        sender
            .Setup(x => x.Send(
                new CorrectReplyCommand(courseId, questionId, reply.Message.Id, "Corrected."),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CorrectReplyResult.Success(reply));

        var endpoint = CreateEndpoint(reply.Message.Id);
        await endpoint.HandleAsync(new QuestionTextRequest { Text = "Corrected." }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var body = await ReadAsync<QuestionMessageResponse>(endpoint.HttpContext);
        Assert.Equal(
            ("Corrected.", QuestionEndpointData.Now.AddMinutes(9), true),
            (body.Text, body.EditedAt!.Value, body.IsMine));
    }

    [Theory]
    [InlineData(CorrectReplyError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(CorrectReplyError.NotYourReply, StatusCodes.Status403Forbidden)]
    [InlineData(CorrectReplyError.CourseArchived, StatusCodes.Status409Conflict)]
    [InlineData(CorrectReplyError.StudentNotEnrolled, StatusCodes.Status409Conflict)]
    public async Task Error_MapsToStatusAndCode(CorrectReplyError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<CorrectReplyCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CorrectReplyResult.Failure(error));

        var endpoint = CreateEndpoint(Guid.NewGuid());
        await endpoint.HandleAsync(new QuestionTextRequest { Text = "Corrected." }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }

    private CorrectReplyEndpoint CreateEndpoint(Guid messageId)
    {
        var endpoint = Create<CorrectReplyEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        endpoint.HttpContext.Request.RouteValues["MessageId"] = messageId;
        return endpoint;
    }
}
