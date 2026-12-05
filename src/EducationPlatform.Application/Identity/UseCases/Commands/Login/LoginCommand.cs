using MediatR;

namespace EducationPlatform.Application.Identity.UseCases.Commands.Login;

/// <summary>005 FR-003, FR-004.</summary>
public sealed record LoginCommand(
    string Email,
    string Password) : IRequest<LoginResult>;
