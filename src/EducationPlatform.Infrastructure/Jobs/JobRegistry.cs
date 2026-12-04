using System.Text.RegularExpressions;
using EducationPlatform.Application.Common.Jobs;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// What features registered at startup: attempt limits per one-off job type and the recurring job
/// definitions. Filled while services are registered, then read by the retry filter and the
/// recurring job registrar.
/// </summary>
public sealed partial class JobRegistry
{
    public const int MinAttempts = 1;
    public const int MaxAttempts = 20;

    private readonly Dictionary<Type, int?> jobs = [];
    private readonly Dictionary<string, RecurringJobDefinition> recurringJobs = new(StringComparer.Ordinal);

    public IReadOnlyCollection<RecurringJobDefinition> RecurringJobs => recurringJobs.Values;

    public void AddJob(Type jobType, int? maxAttempts)
    {
        ArgumentNullException.ThrowIfNull(jobType);

        if (!typeof(IJob).IsAssignableFrom(jobType))
        {
            throw new ArgumentException($"{jobType.Name} does not implement {nameof(IJob)}.", nameof(jobType));
        }

        if (maxAttempts is < MinAttempts or > MaxAttempts)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxAttempts),
                maxAttempts,
                $"Max attempts must be between {MinAttempts} and {MaxAttempts}.");
        }

        if (!jobs.TryAdd(jobType, maxAttempts))
        {
            throw new InvalidOperationException($"Job type {jobType.Name} is already registered.");
        }
    }

    public bool IsRegistered(Type jobType) => jobs.ContainsKey(jobType);

    /// <summary>
    /// The attempt limit registered for <paramref name="jobType"/>, or <paramref name="defaultMaxAttempts"/>
    /// when none was set or the type is unknown.
    /// </summary>
    public int GetMaxAttempts(Type jobType, int defaultMaxAttempts) =>
        jobs.TryGetValue(jobType, out var maxAttempts) && maxAttempts is { } value
            ? value
            : defaultMaxAttempts;

    public void AddRecurringJob(string id, Type jobType, string cron)
    {
        ArgumentNullException.ThrowIfNull(jobType);

        if (string.IsNullOrWhiteSpace(id) || !RecurringJobIdPattern().IsMatch(id))
        {
            throw new ArgumentException(
                $"Recurring job ID '{id}' must be lowercase '<feature>.<action>', for example 'jobs.cleanup-failed'.",
                nameof(id));
        }

        if (!typeof(IRecurringJob).IsAssignableFrom(jobType))
        {
            throw new ArgumentException($"{jobType.Name} does not implement {nameof(IRecurringJob)}.", nameof(jobType));
        }

        if (!IsValidCron(cron))
        {
            throw new ArgumentException(
                $"Cron '{cron}' for recurring job '{id}' must have 5 fields (minute granularity, UTC).",
                nameof(cron));
        }

        if (!recurringJobs.TryAdd(id, new RecurringJobDefinition(id, jobType, cron)))
        {
            throw new InvalidOperationException($"Recurring job '{id}' is already registered.");
        }
    }

    /// <summary>
    /// The recurring jobs with configuration overrides (<c>Jobs:Recurring:&lt;id&gt;</c>) applied.
    /// </summary>
    public IReadOnlyList<RecurringJobDefinition> ResolveRecurringJobs(
        IReadOnlyDictionary<string, string> cronOverrides)
    {
        var errors = ValidateCronOverrides(cronOverrides);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", errors));
        }

        return recurringJobs.Values
            .Select(definition => cronOverrides.TryGetValue(definition.Id, out var cron)
                ? definition with { Cron = cron }
                : definition)
            .ToList();
    }

    public IReadOnlyList<string> ValidateCronOverrides(IReadOnlyDictionary<string, string> cronOverrides)
    {
        var errors = new List<string>();

        foreach (var (id, cron) in cronOverrides)
        {
            if (!recurringJobs.ContainsKey(id))
            {
                errors.Add($"Jobs:Recurring:{id} overrides a recurring job that is not registered.");
            }
            else if (!IsValidCron(cron))
            {
                errors.Add($"Jobs:Recurring:{id} must be a cron expression with 5 fields (minute granularity, UTC).");
            }
        }

        return errors;
    }

    /// <summary>
    /// A shape check: five fields of cron characters. Seconds-level (6-field) expressions are rejected.
    /// Hangfire parses the expression fully when the recurring job is added at startup.
    /// </summary>
    public static bool IsValidCron(string? cron)
    {
        if (string.IsNullOrWhiteSpace(cron))
        {
            return false;
        }

        var fields = cron.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length == 5 && fields.All(field => CronFieldPattern().IsMatch(field));
    }

    [GeneratedRegex("^[a-z][a-z0-9-]*\\.[a-z][a-z0-9-]*$")]
    private static partial Regex RecurringJobIdPattern();

    [GeneratedRegex("^[0-9A-Za-z*,/?#LW-]+$")]
    private static partial Regex CronFieldPattern();
}
