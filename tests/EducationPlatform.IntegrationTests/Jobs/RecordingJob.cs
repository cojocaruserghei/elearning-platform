using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>A test job that records each run in <see cref="JobRuns"/>.</summary>
public sealed record RecordingJob(Guid Id) : IJob;
