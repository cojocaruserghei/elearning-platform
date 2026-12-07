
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
    public const string RoleAttribute = "role";
    public const string ModeratorRole = "moderator";
    public const string ParticipantRole = "participant";
    public const string ObserverIdentityPrefix = "observer-";

    private readonly LiveKitOptions _options = options.Value;

    public Task<ClassroomConnectionToken> GenerateAsync(
        Guid classroomId,
        Guid participantId,
        string participantName,
        bool isModerator,
        bool canPublishMedia,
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

        return Task.FromResult(CreateToken(
            participantId.ToString("N"),
            participantName,
            LiveKitMediaPermissions.CreateGrants(classroomId, isModerator, canPublishMedia),
            new Dictionary<string, string>
            {
                // Read by the recording layout page (013 research R6).
                [RoleAttribute] = isModerator ? ModeratorRole : ParticipantRole
            }));
    }

    public Task<ClassroomConnectionToken> GenerateObserverAsync(
        Guid classroomId,
        Guid userId,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (classroomId == Guid.Empty)
            throw new ArgumentException(
                "Classroom ID cannot be empty.", nameof(classroomId));

        if (userId == Guid.Empty)
            throw new ArgumentException(
                "User ID cannot be empty.", nameof(userId));

        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException(
                "Display name is required.", nameof(displayName));

        // 016 data-model.md "Observer token".
        return Task.FromResult(CreateToken(
            $"{ObserverIdentityPrefix}{userId:N}",
            displayName,
            LiveKitMediaPermissions.CreateObserverGrants(classroomId),
            attributes: null));
    }

    private ClassroomConnectionToken CreateToken(
        string identity,
        string name,
        VideoGrants grants,
        Dictionary<string, string>? attributes)
    {
        var lifetime = TimeSpan.FromMinutes(
            _options.TokenLifetimeMinutes);

        var accessToken = new AccessToken(
                _options.ApiKey,
                _options.ApiSecret)
            .WithIdentity(identity)
            .WithName(name.Trim())
            .WithGrants(grants);

        if (attributes is not null)
        {
            accessToken = accessToken.WithAttributes(attributes);
        }

        var token = accessToken
            .WithTtl(lifetime)
            .ToJwt();

        var expiresAt = timeProvider.GetUtcNow().Add(lifetime);

        return new ClassroomConnectionToken(
            NormalizeWebSocketUrl(string.IsNullOrWhiteSpace(_options.PublicUrl) ? _options.Url : _options.PublicUrl),
            token,
            expiresAt);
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
