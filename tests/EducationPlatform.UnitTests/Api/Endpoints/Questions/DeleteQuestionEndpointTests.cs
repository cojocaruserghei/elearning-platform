using EducationPlatform.Api.Endpoints.Questions;
using EducationPlatform.Application.Courses.Questions.UseCases.Commands.DeleteQuestion;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>029 contracts/questions-api.md section 8.</summary>
public sealed class DeleteQuestionEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid questionId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Success_Returns204()
    {
        sender
            .Setup(x => x.Send(new DeleteQuestionCommand(courseId, questionId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteQuestionResult.Success());

        var endpoint = Create<DeleteQuestionEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(DeleteQuestionError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(DeleteQuestionError.CourseArchived, StatusCodes.Status409Conflict)]
    [InlineData(DeleteQuestionError.HasReply, StatusCodes.Status409Conflict)]
    public async Task Error_MapsToStatusAndCode(DeleteQuestionError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<DeleteQuestionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeleteQuestionResult.Failure(error));

        var endpoint = Create<DeleteQuestionEndpoint>(sender.Object, courseId, questionId, "QuestionId");
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }
}
