namespace EducationPlatform.IntegrationTests.Jobs;

/// <summary>Counts runs of a recurring test job and the most that ran at the same time.</summary>
public sealed class RecurringRuns(TimeSpan duration)
{
    private int count;
    private int running;
    private int maxRunning;

    public int Count => Volatile.Read(ref count);

    public int MaxRunning => Volatile.Read(ref maxRunning);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = Interlocked.Increment(ref running);
        InterlockedMax(ref maxRunning, now);

        try
        {
            await Task.Delay(duration, cancellationToken);
            Interlocked.Increment(ref count);
        }
        finally
        {
            Interlocked.Decrement(ref running);
        }
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while ((current = Volatile.Read(ref target)) < value
            && Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }
}
