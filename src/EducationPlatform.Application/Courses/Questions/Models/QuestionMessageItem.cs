using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Questions.Models;

/// <summary><paramref name="IsMine"/>: the caller wrote it.</summary>
public sealed record QuestionMessageItem(CourseQuestionMessage Message, string? AuthorName, bool IsMine);
