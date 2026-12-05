namespace EducationPlatform.Application.Identity.DTO;

/// <summary>
/// One active teacher for the Admin's teacher picker (007 FR-010, research R2). Only what the picker
/// shows: no email, roles or lockout data.
/// </summary>
public sealed record TeacherOption(
    Guid Id,
    string DisplayName);
