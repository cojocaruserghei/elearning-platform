namespace EducationPlatform.Application.Identity.DTO;

/// <summary>
/// One Active Student for the teacher's invite picker (008 FR-014, research R9). Never carries an
/// email. <see cref="AvatarUrl"/> stays null until 014 adds profile images.
/// </summary>
public sealed record StudentOption(
    Guid Id,
    string DisplayName,
    string? AvatarUrl);
