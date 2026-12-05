using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Api.Endpoints.Students.DTO;

/// <summary>One student in the invite picker. Never carries an email (008 FR-014).</summary>
public sealed record StudentOptionResponse(
    Guid Id,
    string DisplayName,
    string? AvatarUrl)
{
    public static StudentOptionResponse From(StudentOption student) =>
        new(student.Id, student.DisplayName, student.AvatarUrl);
}
