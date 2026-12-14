using EducationPlatform.Api.Endpoints.Questions;
using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.SendReply;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>029 contracts/questions-api.md section 5.</summary>
public sealed class SendReplyEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid questionId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Success_Returns201WithQuestionAndMessage()
    {
        var item = QuestionEndpointData.Item(courseId);
        var message = QuestionEndpointData.Reply(item);
        sender
            .Setup(x => x.Send(new SendReplyCommand(courseId, questionId, "Because."), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SendReplyResult.Success(item, message));

        var endpoint = Create<SendReplyEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(new QuestionTextRequest { Text = "Because." }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status201Created, endpoint.HttpContext.Response.StatusCode);
        var body = await ReadAsync<QuestionMessageSentResponse>(endpoint.HttpContext);
        Assert.Equal(("Answered", true), (body.Question.Status, body.Question.HasReply));
        Assert.Equal("Ana Popescu", body.Question.Student!.DisplayName);
        Assert.Equal(("Because.", "Ion Rusu", true, true), (
            body.Message.Text,
            body.Message.AuthorName,
            body.Message.IsReply,
            body.Message.IsMine));
    }

    [Theory]
    [InlineData(SendReplyError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(SendReplyError.CourseArchived, StatusCodes.Status409Conflict)]
    [InlineData(SendReplyError.StudentNotEnrolled, StatusCodes.Status409Conflict)]
    public async Task Error_MapsToStatusAndCode(SendReplyError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<SendReplyCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(SendReplyResult.Failure(error));

        var endpoint = Create<SendReplyEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(new QuestionTextRequest { Text = "Because." }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }
}
