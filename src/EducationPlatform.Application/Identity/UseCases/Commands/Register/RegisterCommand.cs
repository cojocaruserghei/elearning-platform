using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Register;

/// <summary>005 FR-001, FR-001a: creates a Student account and logs it in.</summary>
public sealed record RegisterCommand(
    string Email,
    string Password,
    string? DisplayName) : IRequest<RegisterResult>;
