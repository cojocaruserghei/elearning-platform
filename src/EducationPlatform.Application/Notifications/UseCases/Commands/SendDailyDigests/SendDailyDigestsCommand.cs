using MediatR;

namespace EducationPlatform.Application.Notifications.UseCases.Commands.SendDailyDigests;

/// <summary>Sends today's digests (US2). <paramref name="BatchSize"/> users are saved together.</summary>
public sealed record SendDailyDigestsCommand(int BatchSize = 50) : IRequest<SendDailyDigestsResult>;
