using System.Text.Json;
using EducationPlatform.Api.Endpoints.CourseInvitations;
using EducationPlatform.Api.Endpoints.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.DeclineInvitation;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.RevokeCourseInvitation;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetCourseInvitations;
using EducationPlatform.Application.CourseInvitations.UseCases.Queries.GetMyInvitations;
using EducationPlatform.Domain.Enums;
using EducationPlatform.UnitTests.Api.Endpoints.Identity;
using FastEndpoints;
using MediatR;
using Microsoft.AspNetCore.Http;
using Moq;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace EducationPlatform.UnitTests.Api.Endpoints.CourseInvitations;

/// <summary>Spec 008 US3 and US4 endpoints: status codes and the contract texts.</summary>
public sealed class InvitationManagementEndpointsTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<ISender> sender = new();

    [Fact]
    public async Task MyInvitations_ReturnsTheItems()
    {
        var item = new MyInvitation(Guid.NewGuid(), Guid.NewGuid(), "Algebra", "Ion", Now);
        sender.Setup(x => x.Send(It.IsAny<GetMyInvitationsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetMyInvitationsResult([item]));
        var endpoint = Create<GetMyInvitationsEndpoint>();

        await endpoint.HandleAsync(CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = JsonSerializer.Deserialize<MyInvitationsResponse>(await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext), Json)!;
        Assert.Equal(new MyInvitationResponse(item.InvitationId, item.CourseId, "Algebra", "Ion", Now), Assert.Single(response.Items));
    }

    [Fact]
    public async Task Decline_Succeeded_Returns204()
    {
        var invitationId = Guid.NewGuid();
        sender.Setup(x => x.Send(new DeclineInvitationCommand(invitationId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeclineInvitationResult.Success());
        var endpoint = Create<DeclineInvitationEndpoint>();

        await endpoint.HandleAsync(new DeclineInvitationRequest { InvitationId = invitationId }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(DeclineInvitationError.Forbidden, 403, null)]
    [InlineData(DeclineInvitationError.NotFound, 404, null)]
    [InlineData(DeclineInvitationError.NotPending, 409, "Invitation is not pending.")]
    [InlineData(DeclineInvitationError.NoLongerValid, 409, "This invitation is no longer valid.")]
    public async Task Decline_Failure_MapsToTheContract(DeclineInvitationError error, int status, string? detail)
    {
        sender.Setup(x => x.Send(It.IsAny<DeclineInvitationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DeclineInvitationResult.Failure(error));
        var endpoint = Create<DeclineInvitationEndpoint>();

        await endpoint.HandleAsync(new DeclineInvitationRequest { InvitationId = Guid.NewGuid() }, CancellationToken.None);

        await AssertProblem(endpoint.HttpContext, status, detail);
    }

    [Fact]
    public async Task CourseInvitations_ReturnsThePage_WithStatusNames()
    {
        var courseId = Guid.NewGuid();
        var item = new CourseInvitationListItem(Guid.NewGuid(), "email", null, "a@example.com", InvitationStatus.Expired, Now, null, "Ion");
        sender.Setup(x => x.Send(new GetCourseInvitationsQuery(courseId, InvitationStatus.Expired, 2, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseInvitationsResult.Success([item], 11, 2, 10));
        var endpoint = Create<GetCourseInvitationsEndpoint>();

        await endpoint.HandleAsync(
            new GetCourseInvitationsRequest { Id = courseId, Status = InvitationStatus.Expired, Page = 2, PageSize = 10 },
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status200OK, endpoint.HttpContext.Response.StatusCode);
        var response = JsonSerializer.Deserialize<CourseInvitationListResponse>(await IdentityEndpointsTests.ReadBodyAsync(endpoint.HttpContext), Json)!;
        Assert.Equal(
            new CourseInvitationItemResponse(item.InvitationId, "email", null, "a@example.com", "Expired", Now, null, "Ion"),
            Assert.Single(response.Items));
        Assert.Equal(2, response.TotalPages);
    }

    [Theory]
    [InlineData(GetCourseInvitationsError.Forbidden, 403)]
    [InlineData(GetCourseInvitationsError.NotFound, 404)]
    public async Task CourseInvitations_Failure_MapsToTheStatus(GetCourseInvitationsError error, int status)
    {
        sender.Setup(x => x.Send(It.IsAny<GetCourseInvitationsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(GetCourseInvitationsResult.Failure(error));
        var endpoint = Create<GetCourseInvitationsEndpoint>();

        await endpoint.HandleAsync(new GetCourseInvitationsRequest { Id = Guid.NewGuid() }, CancellationToken.None);

        Assert.Equal(status, endpoint.HttpContext.Response.StatusCode);
    }

    [Fact]
    public async Task Revoke_Succeeded_Returns204()
    {
        var courseId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();
        sender.Setup(x => x.Send(new RevokeCourseInvitationCommand(courseId, invitationId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RevokeCourseInvitationResult.Success());
        var endpoint = Create<RevokeCourseInvitationEndpoint>();

        await endpoint.HandleAsync(new RevokeCourseInvitationRequest { Id = courseId, InvitationId = invitationId }, CancellationToken.None);

        Assert.Equal(StatusCodes.Status204NoContent, endpoint.HttpContext.Response.StatusCode);
    }

    [Theory]
    [InlineData(RevokeCourseInvitationError.Forbidden, 403, null)]
    [InlineData(RevokeCourseInvitationError.NotFound, 404, null)]
    [InlineData(RevokeCourseInvitationError.NotPending, 409, "Invitation is not pending.")]
    public async Task Revoke_Failure_MapsToTheContract(RevokeCourseInvitationError error, int status, string? detail)
    {
        sender.Setup(x => x.Send(It.IsAny<RevokeCourseInvitationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RevokeCourseInvitationResult.Failure(error));
        var endpoint = Create<RevokeCourseInvitationEndpoint>();

        await endpoint.HandleAsync(new RevokeCourseInvitationRequest { Id = Guid.NewGuid(), InvitationId = Guid.NewGuid() }, CancellationToken.None);

        await AssertProblem(endpoint.HttpContext, status, detail);
    }

    private static async Task AssertProblem(HttpContext httpContext, int status, string? detail)
    {
        Assert.Equal(status, httpContext.Response.StatusCode);
        if (detail is null)
        {
            return;
        }

        var problem = JsonSerializer.Deserialize<ProblemDetails>(await IdentityEndpointsTests.ReadBodyAsync(httpContext), Json)!;
        Assert.Equal(detail, problem.Detail);
    }

    private TEndpoint Create<TEndpoint>()
        where TEndpoint : class, IEndpoint
    {
        var endpoint = Factory.Create<TEndpoint>(sender.Object);
        endpoint.HttpContext.Response.Body = new MemoryStream();
        return endpoint;
    }
}
