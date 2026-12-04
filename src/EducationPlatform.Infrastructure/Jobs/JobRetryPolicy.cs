using Hangfire;

namespace EducationPlatform.Infrastructure.Jobs;

/// <summary>
/// Retries after the first attempt, and what happens to the job when they run out.
/// </summary>
public readonly record struct JobRetryPolicy(int Retries, AttemptsExceededAction OnAttemptsExceeded);
