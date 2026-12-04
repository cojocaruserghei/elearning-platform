using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>A test job whose handler always throws.</summary>
public sealed record FailingJob(Guid Id) : IJob
{
    public const int MaxAttempts = 2;
}
