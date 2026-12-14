using EducationPlatform.Api.Endpoints.Questions;
using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendFollowUp;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>029 contracts/questions-api.md section 4.</summary>
public sealed class SendFollowUpEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid questionId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Success_Returns201WithQuestionAndMessage()
    {
        var item = QuestionEndpointData.Item(courseId, withStudent: false);
        var message = new QuestionMessageItem(
            item.Question.AddFollowUp("And?", QuestionEndpointData.Now.AddMinutes(5)),
            "Ana Popescu",
            IsMine: true);
        sender
            .Setup(x => x.Send(new SendFollowUpCommand(courseId, questionId, "And?"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SendFollowUpResult.Success(item, message));

        var endpoint = Create<SendFollowUpEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(new QuestionTextRequest { Text = "And?" }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status201Created, endpoint.HttpContext.Response.StatusCode);
        var body = await ReadAsync<QuestionMessageSentResponse>(endpoint.HttpContext);
        Assert.Equal(("Waiting", 2), (body.Question.Status, body.Question.MessageCount));
        Assert.Null(body.Question.Student);
        Assert.Equal(("And?", false, true), (body.Message.Text, body.Message.IsReply, body.Message.IsMine));
    }

    [Theory]
    [InlineData(SendFollowUpError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(SendFollowUpError.CourseNotPublished, StatusCodes.Status409Conflict)]
    [InlineData(SendFollowUpError.TooManyInRow, StatusCodes.Status409Conflict)]
    public async Task Error_MapsToStatusAndCode(SendFollowUpError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<SendFollowUpCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SendFollowUpResult.Failure(error));

        var endpoint = Create<SendFollowUpEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(new QuestionTextRequest { Text = "And?" }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }
}
