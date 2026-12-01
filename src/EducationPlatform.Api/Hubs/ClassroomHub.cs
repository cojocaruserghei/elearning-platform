using System.Security.Claims;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;
using EducationPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace EducationPlatform.Api.Hubs;

[Authorize(Roles = "Admin,Teacher,Student")]
public sealed class ClassroomHub(ISender sender) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();

        if (httpContext is null ||
            !Guid.TryParse(
                Convert.ToString(
                    httpContext.Request.RouteValues["classroomId"]),
                out var classroomId) ||
            classroomId == Guid.Empty)
        {
            Context.Abort();
            return;
        }

        var result = await sender.Send(
            new GetLiveClassroomQuery(classroomId),
            Context.ConnectionAborted);

        if (!result.IsSuccess ||
            result.Classroom is null ||
            result.Classroom.Status != LiveClassroomStatus.Open)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            GetGroupName(classroomId),
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    public static string GetGroupName(Guid classroomId)
        => $"classroom-{classroomId:N}";
}
