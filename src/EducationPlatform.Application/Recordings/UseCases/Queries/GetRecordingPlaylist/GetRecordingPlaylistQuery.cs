using MediatR;

namespace EducationPlatform.Application.Recordings.UseCases.Queries.GetRecordingPlaylist;

/// <summary>Anonymous: <paramref name="Token"/> from the playback endpoint is the credential (research R7).</summary>
public sealed record GetRecordingPlaylistQuery(Guid RecordingId, string? Token) : IRequest<GetRecordingPlaylistResult>;
