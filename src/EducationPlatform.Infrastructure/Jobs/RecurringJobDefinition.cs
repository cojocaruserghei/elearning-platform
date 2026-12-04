namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// A recurring job registered with <c>AddRecurringJob</c>: a stable ID, the
/// <see cref="EducationPlatform.Application.Common.Jobs.IRecurringJob"/> type and a UTC cron expression.
/// </summary>
public sealed record RecurringJobDefinition(string Id, Type JobType, string Cron);
