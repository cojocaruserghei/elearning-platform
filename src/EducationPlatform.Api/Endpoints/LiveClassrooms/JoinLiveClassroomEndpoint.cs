using EducationPlatform.Api.Endpoints.LiveClassrooms.DTO;
using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;
using EducationPlatform.Domain.Enums;
using FastEndpoints;
using MediatR;

namespace EducationPlatform.Api.Endpoints.LiveClassrooms;

public sealed class JoinLiveClassroomEndpoint(
    ISender sender,
    ICurrentUser currentUser,
    IUserProfileRepository userProfileRepository,
    IClassroomConnectionTokenProvider tokenProvider)
    : EndpointWithoutRequest<JoinLiveClassroomResponse>
{
    public override void Configure()
    {
        Post("/api/classrooms/{ClassroomId:guid}/join");
        Policies("AuthenticatedUser");
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var classroomId = Route<Guid>("ClassroomId");

        if (!currentUser.IsAuthenticated ||
            currentUser.UserId is not Guid participantId)
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var classroomResult = await sender.Send(
            new GetLiveClassroomQuery(classroomId),
            ct);

        if (!classroomResult.IsSuccess)
        {
            switch (classroomResult.Error)
            {
                case GetLiveClassroomError.Forbidden:
                    await Send.ForbiddenAsync(ct);
                    return;

                case GetLiveClassroomError.NotFound:
                    await Send.NotFoundAsync(ct);
                    return;

                default:
                    await Send.ErrorsAsync(500, ct);
                    return;
            }
        }

        var classroom = classroomResult.Classroom!;

        if (classroom.Status != LiveClassroomStatus.Open)
        {
            await Send.ErrorsAsync(409, ct);
            return;
        }

        var displayName = await userProfileRepository.GetDisplayNameAsync(
            participantId,
            ct);

        if (string.IsNullOrWhiteSpace(displayName))
        {
            await Send.ErrorsAsync(400, ct);
            return;
        }

        var isModerator =
            currentUser.IsInRole("Admin") ||
            currentUser.IsInRole("Teacher");

        var connectionToken = await tokenProvider.GenerateAsync(
            classroomId,
            participantId,
            displayName,
            isModerator,
            ct);

        await Send.OkAsync(
            new JoinLiveClassroomResponse(
                connectionToken.ServerUrl,
                connectionToken.AccessToken,
                connectionToken.ExpiresAt,
                participantId,
                displayName,
                isModerator),
            ct);
    }
}
