namespace EducationPlatform.Application.Courses.Questions.Models;

/// <summary><paramref name="DisplayName"/> is null when the student has none; never an email address.</summary>
public sealed record QuestionStudent(Guid Id, string? DisplayName, bool IsEnrolled);
