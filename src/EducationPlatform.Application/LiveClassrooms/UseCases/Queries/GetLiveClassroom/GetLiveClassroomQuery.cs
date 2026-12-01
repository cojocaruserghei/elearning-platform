using MediatR;

namespace EducationPlatform.Application.LiveClassrooms.UseCases.Queries.GetLiveClassroom;

public sealed record GetLiveClassroomQuery(Guid ClassroomId)
    : IRequest<GetLiveClassroomResult>;
