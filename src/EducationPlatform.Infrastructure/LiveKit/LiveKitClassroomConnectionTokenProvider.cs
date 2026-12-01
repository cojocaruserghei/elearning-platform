
using EducationPlatform.Application.LiveClassrooms.DTO;
using EducationPlatform.Application.LiveClassrooms.Interfaces;
using Livekit.Server.Sdk.Dotnet;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.LiveKit;

public sealed class LiveKitClassroomConnectionTokenProvider(
    IOptions<LiveKitOptions> options,
    TimeProvider timeProvider)
    : IClassroomConnectionTokenProvider
{
    private readonly LiveKitOptions _options = options.Value;

    public Task<ClassroomConnectionToken> GenerateAsync(
        Guid classroomId,
        Guid participantId,
        string participantName,
        bool isModerator,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (classroomId == Guid.Empty)
            throw new ArgumentException(
                "Classroom ID cannot be empty.", nameof(classroomId));

        if (participantId == Guid.Empty)
            throw new ArgumentException(
                "Participant ID cannot be empty.", nameof(participantId));

        if (string.IsNullOrWhiteSpace(participantName))
            throw new ArgumentException(
                "Participant name is required.", nameof(participantName));

        var roomName = $"classroom-{classroomId:N}";
        var participantIdentity = participantId.ToString("N");
        var lifetime = TimeSpan.FromMinutes(
            _options.TokenLifetimeMinutes);

        var token = new AccessToken(
                _options.ApiKey,
                _options.ApiSecret)
            .WithIdentity(participantIdentity)
            .WithName(participantName.Trim())
            .WithGrants(new VideoGrants
            {
                RoomJoin = true,
                Room = roomName,
                CanPublish = true,
                CanSubscribe = true,
                CanPublishData = false,
                RoomAdmin = isModerator
            })
            .WithTtl(lifetime)
            .ToJwt();

        var expiresAt = timeProvider.GetUtcNow().Add(lifetime);

        return Task.FromResult(
            new ClassroomConnectionToken(
                NormalizeWebSocketUrl(_options.Url),
                token,
                expiresAt));
    }

    private static string NormalizeWebSocketUrl(string url)
    {
        var uri = new Uri(url, UriKind.Absolute);

        var scheme = uri.Scheme switch
        {
            "http" => "ws",
            "https" => "wss",
            "ws" => "ws",
            "wss" => "wss",
            _ => throw new InvalidOperationException(
                "Unsupported LiveKit URL scheme.")
        };

        var builder = new UriBuilder(uri)
        {
            Scheme = scheme,
            Port = uri.IsDefaultPort
                ? -1
                : uri.Port
        };

        return builder.Uri.ToString().TrimEnd('/');
    }
}
