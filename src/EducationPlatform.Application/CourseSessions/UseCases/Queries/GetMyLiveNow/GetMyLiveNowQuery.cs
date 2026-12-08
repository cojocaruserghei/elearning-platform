using MediatR;

namespace EducationPlatform.Application.CourseSessions.UseCases.Queries.GetMyLiveNow;

/// <summary>The caller's live sessions and their sessions in the next seven days (018 research R1).</summary>
public sealed record GetMyLiveNowQuery : IRequest<GetMyLiveNowResult>;
