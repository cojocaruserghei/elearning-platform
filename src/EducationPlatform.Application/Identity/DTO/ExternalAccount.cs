namespace EducationPlatform.Application.Identity.DTO;

/// <summary>
/// An account found for an external sign-in (023 research R5). <see cref="Email"/> is the account's own
/// address, used for the warning e-mail. Never returned to a client.
/// </summary>
public sealed record ExternalAccount(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    string? PreferredLanguage);
