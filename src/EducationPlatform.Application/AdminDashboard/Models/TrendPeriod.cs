namespace EducationPlatform.Application.AdminDashboard.Models;

/// <summary>A period's first day in the Admin's time zone, and the instant (UTC) that day starts.</summary>
public sealed record TrendPeriod(DateOnly Date, DateTimeOffset StartsAt);
