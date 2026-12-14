using EducationPlatform.Application.Courses.Questions.Models;

namespace EducationPlatform.Api.Endpoints.Questions.DTO;

public sealed record QuestionStudentResponse(Guid Id, string? DisplayName, bool IsEnrolled)
{
    public static QuestionStudentResponse? From(QuestionStudent? student) =>
        student is null ? null : new QuestionStudentResponse(student.Id, student.DisplayName, student.IsEnrolled);
}
