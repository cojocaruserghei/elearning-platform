using EducationPlatform.Application.Identity.DTO;

namespace EducationPlatform.Api.Endpoints.Users.DTO;

/// <summary>One teacher in the Admin's picker: only the ID and display name (007 contract).</summary>
public sealed record TeacherOptionResponse(
    Guid Id,
    string DisplayName)
{
    public static TeacherOptionResponse From(TeacherOption teacher) =>
        new(teacher.Id, teacher.DisplayName);
}
