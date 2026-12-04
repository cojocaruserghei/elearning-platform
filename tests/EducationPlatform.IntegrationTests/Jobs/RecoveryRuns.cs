using System.Collections.Concurrent;

namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>Attempts, cancellations and completions of <see cref="RecoveryJob"/>s, keyed by job ID.</summary>
public static class RecoveryRuns
{
    private static readonly ConcurrentDictionary<Guid, int> Attempts = new();
    private static readonly ConcurrentDictionary<Guid, DateTimeOffset> CancelledAt = new();
    private static readonly ConcurrentDictionary<Guid, int> Completions = new();
    private static readonly ConcurrentDictionary<Guid, TaskCompletionSource> Releases = new();

    public static int Start(Guid id) => Attempts.AddOrUpdate(id, 1, (_, count) => count + 1);

    public static int AttemptsFor(Guid id) => Attempts.TryGetValue(id, out var count) ? count : 0;

    public static void MarkCancelled(Guid id) => CancelledAt[id] = DateTimeOffset.UtcNow;

    public static DateTimeOffset? CancelledAtFor(Guid id) => CancelledAt.TryGetValue(id, out var at) ? at : null;

    public static void Complete(Guid id) => Completions.AddOrUpdate(id, 1, (_, count) => count + 1);

    public static int CompletionsFor(Guid id) => Completions.TryGetValue(id, out var count) ? count : 0;

    public static Task WaitForReleaseAsync(Guid id) => GetRelease(id).Task;

    public static void Release(Guid id) => GetRelease(id).TrySetResult();

    private static TaskCompletionSource GetRelease(Guid id) =>
        Releases.GetOrAdd(id, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
}
