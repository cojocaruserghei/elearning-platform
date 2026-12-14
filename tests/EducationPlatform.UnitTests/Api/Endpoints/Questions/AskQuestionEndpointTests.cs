using EducationPlatform.Api.Endpoints.Questions;
using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.Models;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.AskQuestion;
using EducationPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>029 contracts/questions-api.md section 1.</summary>
public sealed class AskQuestionEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Success_Returns201WithTheQuestion()
    {
        var item = QuestionEndpointData.Item(courseId, withStudent: false);
        sender
            .Setup(x => x.Send(new AskQuestionCommand(courseId, "Why?"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AskQuestionResult.Success(item));

        var endpoint = Create<AskQuestionEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(new AskQuestionRequest { Text = "Why?" }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status201Created, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(
            $"/api/courses/{courseId}/questions/{item.Question.Id}/messages",
            endpoint.HttpContext.Response.Headers.Location.ToString());

        var body = await ReadAsync<QuestionResponse>(endpoint.HttpContext);
        Assert.Equal(("Waiting", "Why?", 1, false), (body.Status, body.Text, body.MessageCount, body.HasReply));
        Assert.Equal(item.Question.LastMessageId, body.LastMessageId);
        Assert.Null(body.Student);
        Assert.Equal(("Recording", "Week 3", 760, true), (
            body.Source!.Kind,
            body.Source.Title,
            body.Source.TimeSeconds,
            body.Source.Available));
    }

    [Fact]
    public async Task Source_IsPassedOn()
    {
        var itemId = Guid.NewGuid();
        var command = new AskQuestionCommand(
            courseId, "Why?", new QuestionSourceChoice(QuestionSourceKind.Recording, itemId, 90));
        sender
            .Setup(x => x.Send(command, It.IsAny<CancellationToken>()))
            .ReturnsAsync(AskQuestionResult.Success(QuestionEndpointData.Item(courseId, withStudent: false)));

        var endpoint = Create<AskQuestionEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(Request("recording", itemId, 90), CancellationToken.None);

        Assert.Equal(StatusCodes.Status201Created, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData("Homework")]
    [InlineData("1")]
    [InlineData(null)]
    public async Task UnknownKindOfSource_Returns400(string? kind)
    {
        var endpoint = Create<AskQuestionEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(Request(kind, Guid.NewGuid()), CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        sender.VerifyNoOtherCalls();
    }

    private static AskQuestionRequest Request(string? kind, Guid itemId, int? time = null) => new()
    {
        Text = "Why?",
        Source = new AskQuestionSourceRequest { Kind = kind, ItemId = itemId, TimeSeconds = time }
    };

    [Theory]
    [InlineData(AskQuestionError.InvalidSource, StatusCodes.Status400BadRequest)]
    [InlineData(AskQuestionError.InvalidSourceTime, StatusCodes.Status400BadRequest)]
    [InlineData(AskQuestionError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(AskQuestionError.NotEnrolled, StatusCodes.Status403Forbidden)]
    [InlineData(AskQuestionError.CourseNotPublished, StatusCodes.Status409Conflict)]
    [InlineData(AskQuestionError.TooManyWaiting, StatusCodes.Status409Conflict)]
    public async Task Error_MapsToStatusAndCode(AskQuestionError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<AskQuestionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AskQuestionResult.Failure(error));

        var endpoint = Create<AskQuestionEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(new AskQuestionRequest { Text = "Why?" }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }
}
