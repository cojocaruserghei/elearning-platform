using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Application.Recordings.Jobs.StartSessionRecording;

/// <summary>Starts recording a session that has just started (spec 013 FR-001, research R1).</summary>
public sealed record StartSessionRecordingJob(Guid SessionId) : IJob;
