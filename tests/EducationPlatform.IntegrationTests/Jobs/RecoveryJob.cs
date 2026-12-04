using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>
/// A test job whose first attempt never finishes on its own: with <paramref name="IgnoresCancellation"/>
/// it blocks like a crashed process, otherwise it waits until the shutdown token is cancelled. Later
/// attempts complete at once. Runs are recorded in <see cref="RecoveryRuns"/>.
/// </summary>
public sealed record RecoveryJob(Guid Id, bool IgnoresCancellation) : IJob;
