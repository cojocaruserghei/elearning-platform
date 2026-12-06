using EducationPlatform.Api.Endpoints.Faq;
using EducationPlatform.Api.Endpoints.Faq.DTO;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.AddFaqItem;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.DeleteFaqItem;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.ReorderFaqItems;
using EducationPlatform.Application.Courses.Faq.UseCases.Commands.UpdateFaqItem;
using EducationPlatform.Application.Courses.Faq.UseCases.Queries.GetCourseFaq;
using EducationPlatform.Domain.Entities;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Constraints;
using Moq;
using static EducationPlatform.UnitTests.Api.Endpoints.Materials.MaterialEndpointTestKit;

namespace EducationPlatform.UnitTests.Api.Endpoints.Faq;

/// <summary>contracts/faq-api.md: the five FAQ endpoints.</summary>
public sealed class FaqEndpointTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
    private readonly Guid courseId = Guid.NewGuid();
    private readonly Guid itemId = Guid.NewGuid();
    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task Get_ReturnsTheItems()
    {
        var item = CourseFaqItem.Create(Guid.NewGuid(), courseId, "Where?", "**Here**", 0, Now);
        sender
            .Setup(x => x.Send(new GetCourseFaqQuery(courseId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseFaqResult.Success([item]));

        var endpoint = Create<GetCourseFaqEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(CancellationToken.None);

        var body = await ReadAsync<GetCourseFaqResponse>(endpoint.HttpContext);
        Assert.Equal(new FaqItemResponse(item.Id, "Where?", "**Here**", 0, Now), Assert.Single(body.Items));
    }

    [Fact]
    public async Task Get_NotFound_Returns404()
    {
        sender
            .Setup(x => x.Send(It.IsAny<GetCourseFaqQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseFaqResult.Failure(GetCourseFaqError.NotFound));

        var endpoint = Create<GetCourseFaqEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status404NotFound, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal("NotFound", await ReadErrorAsync(endpoint.HttpContext));
    }

    [Fact]
    public async Task Add_Returns201WithLocation()
    {
        var item = CourseFaqItem.Create(Guid.NewGuid(), courseId, "Q?", "A.", 3, Now);
        sender
            .Setup(x => x.Send(new AddFaqItemCommand(courseId, "Q?", "A."), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AddFaqItemResult.Success(item));

        var endpoint = Create<AddFaqItemEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(new FaqItemRequest { Question = "Q?", Answer = "A." }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status201Created, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal($"/api/courses/{courseId}/faq/{item.Id}", endpoint.HttpContext.Response.Headers.Location.ToString());
        Assert.Equal(3, (await ReadAsync<FaqItemResponse>(endpoint.HttpContext)).SortOrder);
    }

    [Theory]
    [InlineData(AddFaqItemError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(AddFaqItemError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(AddFaqItemError.CourseArchived, StatusCodes.Status409Conflict)]
    [InlineData(AddFaqItemError.FaqLimitReached, StatusCodes.Status409Conflict)]
    public async Task Add_Error_MapsToStatusAndCode(AddFaqItemError error, int status)
    {
        sender
            .Setup(x => x.Send(It.IsAny<AddFaqItemCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(AddFaqItemResult.Failure(error));

        var endpoint = Create<AddFaqItemEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(new FaqItemRequest { Question = "Q?", Answer = "A." }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
    }

    [Theory]
    [InlineData(null, StatusCodes.Status204NoContent)]
    [InlineData(UpdateFaqItemError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(UpdateFaqItemError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(UpdateFaqItemError.CourseArchived, StatusCodes.Status409Conflict)]
    public async Task Update_MapsTheResult(UpdateFaqItemError? error, int status)
    {
        sender
            .Setup(x => x.Send(new UpdateFaqItemCommand(courseId, itemId, "Q?", "A."), It.IsAny<CancellationToken>()))
            .ReturnsAsync(error is null ? UpdateFaqItemResult.Success() : UpdateFaqItemResult.Failure(error.Value));

        var endpoint = Create<UpdateFaqItemEndpoint>(sender.Object, courseId, itemId, "ItemId");
        await endpoint.HandleAsync(new FaqItemRequest { Question = "Q?", Answer = "A." }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(null, StatusCodes.Status204NoContent)]
    [InlineData(ReorderFaqItemsError.OrderMismatch, StatusCodes.Status400BadRequest)]
    [InlineData(ReorderFaqItemsError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ReorderFaqItemsError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ReorderFaqItemsError.CourseArchived, StatusCodes.Status409Conflict)]
    public async Task Reorder_MapsTheResult(ReorderFaqItemsError? error, int status)
    {
        ReorderFaqItemsCommand? sent = null;
        sender
            .Setup(x => x.Send(It.IsAny<ReorderFaqItemsCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ReorderFaqItemsResult>, CancellationToken>((c, _) => sent = (ReorderFaqItemsCommand)c)
            .ReturnsAsync(error is null ? ReorderFaqItemsResult.Success() : ReorderFaqItemsResult.Failure(error.Value));

        var endpoint = Create<ReorderFaqItemsEndpoint>(sender.Object, courseId);
        await endpoint.HandleAsync(new ReorderFaqItemsRequest { ItemIds = [itemId] }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
        Assert.Equal([itemId], sent!.ItemIds);
        if (error is not null)
        {
            Assert.Equal(error.ToString(), await ReadErrorAsync(endpoint.HttpContext));
        }
    }

    [Theory]
    [InlineData(null, StatusCodes.Status204NoContent)]
    [InlineData(DeleteFaqItemError.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(DeleteFaqItemError.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(DeleteFaqItemError.CourseArchived, StatusCodes.Status409Conflict)]
    public async Task Delete_MapsTheResult(DeleteFaqItemError? error, int status)
    {
        sender
            .Setup(x => x.Send(new DeleteFaqItemCommand(courseId, itemId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(error is null ? DeleteFaqItemResult.Success() : DeleteFaqItemResult.Failure(error.Value));

        var endpoint = Create<DeleteFaqItemEndpoint>(sender.Object, courseId, itemId, "ItemId");
        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public void OrderRoute_IsNotMatchedByTheItemRoutes()
    {
        Assert.Equal(["/api/courses/{CourseId:guid}/faq/order"], Routes<ReorderFaqItemsEndpoint>());
        Assert.Equal(["/api/courses/{CourseId:guid}/faq/{ItemId:guid}"], Routes<UpdateFaqItemEndpoint>());
        Assert.Equal(["/api/courses/{CourseId:guid}/faq/{ItemId:guid}"], Routes<DeleteFaqItemEndpoint>());

        var values = new RouteValueDictionary { ["ItemId"] = "order" };
        Assert.False(new GuidRouteConstraint().Match(null, null, "ItemId", values, RouteDirection.IncomingRequest));
    }

    private string[] Routes<TEndpoint>()
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender.Object);
        ((BaseEndpoint)(object)endpoint).Configure();
        return endpoint.Definition.Routes;
    }
}
