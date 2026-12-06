using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Register;

/// <summary>
/// 005 FR-001, FR-001a: creates a Student account and logs it in. <see cref="PreferredLanguage"/> is the
/// UI language at sign-up (014 research R8): en, ro, ru or null.
/// </summary>
public sealed record RegisterCommand(
    string Email,
    string Password,
    string? DisplayName,
    string? PreferredLanguage = null) : IRequest<RegisterResult>;
