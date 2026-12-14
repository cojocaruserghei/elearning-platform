using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Application.Courses.Questions.Models;

/// <summary>What the student picked. <paramref name="TimeSeconds"/> is only for a recording.</summary>
public sealed record QuestionSourceChoice(QuestionSourceKind Kind, Guid ItemId, int? TimeSeconds = null);
