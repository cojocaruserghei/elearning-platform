using EducationPlatform.Api.Endpoints.Questions;
using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetQuestionMessages;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>029 contracts/questions-api.md section 3.</summary>
public sealed class GetQuestionMessagesEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid questionId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Success_ReturnsTheConversation()
    {
        var before = Guid.NewGuid();
        var item = QuestionEndpointData.Item(courseId);
        var message = QuestionEndpointData.Reply(item);
        sender
            .Setup(x => x.Send(
                new GetQuestionMessagesQuery(courseId, questionId, before),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetQuestionMessagesResult.Success(new QuestionConversation(item, [message], true)));

        var endpoint = Create<GetQuestionMessagesEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(new GetQuestionMessagesRequest { Before = before }, CancellationToken.None);

        var body = await ReadAsync<GetQuestionMessagesResponse>(endpoint.HttpContext);
        Assert.Equal(item.Question.Id, body.Question.Id);
        Assert.Equal(message.Message.Id, Assert.Single(body.Messages).Id);
        Assert.True(body.HasEarlier);
    }

    [Theory]
    [InlineData(GetQuestionMessagesError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(GetQuestionMessagesError.InvalidBefore, StatusCodes.Status400BadRequest)]
    public async Task Error_MapsToStatusAndCode(GetQuestionMessagesError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetQuestionMessagesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetQuestionMessagesResult.Failure(error));

        var endpoint = Create<GetQuestionMessagesEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(new GetQuestionMessagesRequest(), CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }
}
