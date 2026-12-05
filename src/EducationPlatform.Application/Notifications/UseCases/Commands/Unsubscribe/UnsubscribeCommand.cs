using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.Unsubscribe;

/// <summary>The token from an unsubscribe link (research R9). Never logged.</summary>
public sealed record UnsubscribeCommand(string? Token) : IRequest<UnsubscribeResult>;
