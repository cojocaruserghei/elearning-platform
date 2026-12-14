using EducationPlatform.Api.Endpoints.Questions;
using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.ResolveQuestion;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>029 contracts/questions-api.md section 7.</summary>
public sealed class ResolveQuestionEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid questionId = Guid.NewGuid();
    private readonly Guid lastMessageId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Success_Returns200WithTheQuestion()
    {
        var item = QuestionEndpointData.Item(courseId);
        item.Question.Resolve();
        sender
            .Setup(x => x.Send(
                new ResolveQuestionCommand(courseId, questionId, lastMessageId),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResolveQuestionResult.Success(item));

        var endpoint = Create<ResolveQuestionEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(
            new ResolveQuestionRequest { LastMessageId = lastMessageId },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("Resolved", (await ReadAsync<QuestionResponse>(endpoint.HttpContext)).Status);
    }

    [Theory]
    [InlineData(ResolveQuestionError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ResolveQuestionError.CourseArchived, StatusCodes.Status409Conflict)]
    [InlineData(ResolveQuestionError.StudentNotEnrolled, StatusCodes.Status409Conflict)]
    [InlineData(ResolveQuestionError.NewMessage, StatusCodes.Status409Conflict)]
    public async Task Error_MapsToStatusAndCode(ResolveQuestionError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<ResolveQuestionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ResolveQuestionResult.Failure(error));

        var endpoint = Create<ResolveQuestionEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(
            new ResolveQuestionRequest { LastMessageId = lastMessageId },
            CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }
}
