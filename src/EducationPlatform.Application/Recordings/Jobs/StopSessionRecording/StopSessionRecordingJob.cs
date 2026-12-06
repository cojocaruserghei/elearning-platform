using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Recordings.Jobs.StopSessionRecording;

/// <summary>Stops recording a session that has just been completed (research R2).</summary>
public sealed record StopSessionRecordingJob(Guid SessionId) : IJob;
