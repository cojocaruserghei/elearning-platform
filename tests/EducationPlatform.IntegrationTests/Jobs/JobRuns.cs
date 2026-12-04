using System.Collections.Concurrent;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>
/// Runs of test jobs, keyed by the job's ID. Jobs run on Hangfire worker threads in new DI scopes, so
/// the record is static; every test uses fresh IDs.
/// </summary>
public static class JobRuns
{
    private static readonly ConcurrentDictionary<Guid, int> Counts = new();

    public static void Record(Guid id) => Counts.AddOrUpdate(id, 1, (_, count) => count + 1);

    public static int CountFor(Guid id) => Counts.TryGetValue(id, out var count) ? count : 0;
}
