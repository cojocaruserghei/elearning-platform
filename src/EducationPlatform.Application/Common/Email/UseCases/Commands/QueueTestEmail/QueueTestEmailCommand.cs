using MediatR;

namespace EducationPlatform.Application.Common.Email.UseCases.Commands.QueueTestEmail;

public sealed record QueueTestEmailCommand(string To, string? Language)
    : IRequest<QueueTestEmailResult>;
