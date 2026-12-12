namespace EducationPlatform.Application.AdminDashboard.Models;

/// <summary>One point of the trend chart. The date is the period's first day in the Admin's time zone.</summary>
public sealed record PeriodCount(DateOnly PeriodStart, int Enrollments, int Registrations);
