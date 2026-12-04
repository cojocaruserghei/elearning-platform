using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>
/// A recurring test job that counts its runs and how many overlap. Each test uses its own
/// <see cref="Runs"/> instance, set before servers start.
/// </summary>
public sealed class CountingRecurringJob : IRecurringJob
{
    public static RecurringRuns Runs { get; set; } = new(TimeSpan.Zero);

    public Task RunAsync(CancellationToken cancellationToken) => Runs.RunAsync(cancellationToken);
}
