using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Jobs;

public sealed class JobsOptionsValidator(
    IHostEnvironment environment,
    JobRegistry registry)
    : IValidateOptions<JobsOptions>
{
    public ValidateOptionsResult Validate(string? name, JobsOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Schema) ||
            string.Equals(options.Schema, "public", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Jobs Schema is required and must not be 'public'.");
        }

        var server = options.Server;

        if (server.WorkerCount is < 1 or > 64)
        {
            errors.Add("Jobs Server:WorkerCount must be between 1 and 64.");
        }

        AddIfOutside(errors, "Server:QueuePollInterval", server.QueuePollInterval, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
        AddIfOutside(errors, "Server:SchedulePollingInterval", server.SchedulePollingInterval, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
        AddIfOutside(errors, "Server:ShutdownTimeout", server.ShutdownTimeout, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(5));
        AddIfOutside(errors, "InvisibilityTimeout", options.InvisibilityTimeout, TimeSpan.FromMinutes(1), TimeSpan.FromHours(24));

        if (options.DefaultMaxAttempts is < JobRegistry.MinAttempts or > JobRegistry.MaxAttempts)
        {
            errors.Add($"Jobs DefaultMaxAttempts must be between {JobRegistry.MinAttempts} and {JobRegistry.MaxAttempts}.");
        }

        if (options.SucceededRetention < TimeSpan.FromDays(1))
        {
            errors.Add("Jobs SucceededRetention must be at least 1 day.");
        }

        if (options.FailedRetention < TimeSpan.FromDays(1))
        {
            errors.Add("Jobs FailedRetention must be at least 1 day.");
        }

        if (string.IsNullOrWhiteSpace(options.Dashboard.Path) || !options.Dashboard.Path.StartsWith('/'))
        {
            errors.Add("Jobs Dashboard:Path must start with '/'.");
        }

        // Until an Admin can be authenticated on a browser page, the dashboard is local-only and
        // Development-only (spec FR-010).
        if (options.Dashboard.Enabled && !environment.IsDevelopment())
        {
            errors.Add("Jobs Dashboard:Enabled is allowed only in the Development environment.");
        }

        errors.AddRange(registry.ValidateCronOverrides(options.Recurring));

        return errors.Count > 0
            ? ValidateOptionsResult.Fail(errors)
            : ValidateOptionsResult.Success;
    }

    private static void AddIfOutside(List<string> errors, string key, TimeSpan value, TimeSpan min, TimeSpan max)
    {
        if (value < min || value > max)
        {
            errors.Add($"Jobs {key} must be between {min} and {max}.");
        }
    }
}
