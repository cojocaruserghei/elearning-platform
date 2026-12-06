using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Commands.WatchLiveClassroom;

/// <summary>016 US3: an Admin watches a live classroom without being seen.</summary>
public sealed record WatchLiveClassroomCommand(Guid ClassroomId)
    : IRequest<WatchLiveClassroomResult>;
