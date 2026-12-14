using EducationPlatform.Domain.Entities;

namespace EducationPlatform.Application.Courses.Questions.Models;

/// <summary>
/// A question as a list shows it (029 data-model.md "Read models"). <paramref name="Text"/> is the first
/// message; <paramref name="Student"/> is only for the teacher.
/// </summary>
public sealed record QuestionListItem(
    CourseQuestion Question,
    string Text,
    QuestionStudent? Student,
    bool SourceAvailable);
