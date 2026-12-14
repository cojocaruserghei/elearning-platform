using EducationPlatform.Api.Endpoints.Questions;
using EducationPlatform.Api.Endpoints.Questions.DTO;
using EducationPlatform.Application.Courses.Questions.UseCases.Queries.GetCourseQuestions;
using EducationPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Questions;

/// <summary>029 contracts/questions-api.md section 2.</summary>
public sealed class GetCourseQuestionsEndpointTests
{
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Success_ReturnsThePage()
    {
        var item = QuestionEndpointData.Item(courseId);
        sender
            .Setup(x => x.Send(
                new GetCourseQuestionsQuery(courseId, QuestionStatus.Waiting, 2, 10),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseQuestionsResult.Success([item], 11, 7));

        var endpoint = Create<GetCourseQuestionsEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(
            new GetCourseQuestionsRequest { Status = "waiting", PageNumber = 2, PageSize = 10 },
            CancellationToken.None);

        var body = await ReadAsync<GetCourseQuestionsResponse>(endpoint.HttpContext);
        Assert.Equal(item.Question.Id, Assert.Single(body.Items).Id);
        Assert.Equal((11, 2, 10, 2, 7), (
            body.TotalCount,
            body.PageNumber,
            body.PageSize,
            body.TotalPages,
            body.WaitingCount));
    }

    [Theory]
    [InlineData("bogus")]
    [InlineData("1")]
    [InlineData("Waiting,Answered")]
    public async Task UnknownStatus_IsAValidationError(string status)
    {
        var endpoint = Create<GetCourseQuestionsEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(new GetCourseQuestionsRequest { Status = status }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status400BadRequest, endpoint.HttpContext.Response.StatusCode);
        sender.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NotFound_Returns404()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseQuestionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseQuestionsResult.Failure(GetCourseQuestionsError.NotFound));

        var endpoint = Create<GetCourseQuestionsEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(new GetCourseQuestionsRequest(), CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("NotFound", await ReadErrorAsync(endpoint.HttpContext));
    }
}
