using System.Buffers;
using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using EducationPlatform.Application.Recordings.Interfaces;
using EducationPlatform.Application.Recordings.Models;
using EducationPlatform.Infrastructure.Notifications;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Recordings;

/// <summary>
/// Playback tokens (research R7), the same scheme as <see cref="UnsubscribeTokenSigner"/>:
/// <c>base64url(version, keyId, recordingId, userId, expiresAtUnixSeconds)</c> + "." +
/// <c>base64url(HMAC-SHA256)</c>. The first configured key signs; every key verifies, so a key can be
/// rotated by putting the new one first. Tokens are never logged.
/// </summary>
public sealed class PlaybackTokenSigner : IPlaybackTokenSigner
{
    public const byte Version = 1;

    private const int PayloadLength = 1 + 1 + 16 + 16 + 8;
    private const int MacLength = 32;
    private const int MaxTokenLength = 200;

    private readonly Dictionary<byte, byte[]> keys = [];
    private readonly byte signingKeyId;
    private readonly TimeProvider timeProvider;

    public PlaybackTokenSigner(IOptions<RecordingSettings> options, TimeProvider timeProvider)
    {
        this.timeProvider = timeProvider;

        foreach (var key in options.Value.Playback.Keys)
        {
            if (key.Id is >= 1 and <= 255 &&
                NotificationSettingsValidator.TryDecodeSecret(key.Secret, out var secret) &&
                secret.Length >= PlaybackKey.MinSecretBytes &&
                keys.TryAdd((byte)key.Id, secret) &&
                signingKeyId == 0)
            {
                signingKeyId = (byte)key.Id;
            }
        }
    }

    public string Sign(PlaybackToken token)
    {
        ArgumentNullException.ThrowIfNull(token);

        if (signingKeyId == 0)
        {
            throw new InvalidOperationException("No recording playback signing key is configured.");
        }

        var payload = new byte[PayloadLength];
        payload[0] = Version;
        payload[1] = signingKeyId;
        token.RecordingId.TryWriteBytes(payload.AsSpan(2, 16));
        token.UserId.TryWriteBytes(payload.AsSpan(18, 16));
        BinaryPrimitives.WriteInt64BigEndian(payload.AsSpan(34, 8), token.ExpiresAt.ToUnixTimeSeconds());

        var mac = HMACSHA256.HashData(keys[signingKeyId], payload);

        return $"{Base64Url.EncodeToString(payload)}.{Base64Url.EncodeToString(mac)}";
    }

    public bool TryRead(string? token, out PlaybackToken playbackToken)
    {
        playbackToken = null!;

        if (string.IsNullOrEmpty(token) || token.Length > MaxTokenLength)
        {
            return false;
        }

        var dot = token.IndexOf('.', StringComparison.Ordinal);
        if (dot <= 0 || dot != token.LastIndexOf('.'))
        {
            return false;
        }

        var payload = new byte[PayloadLength + 2];
        var mac = new byte[MacLength + 2];

        if (Base64Url.DecodeFromChars(token.AsSpan(0, dot), payload, out _, out var payloadLength) != OperationStatus.Done ||
            Base64Url.DecodeFromChars(token.AsSpan(dot + 1), mac, out _, out var macLength) != OperationStatus.Done ||
            payloadLength != PayloadLength ||
            macLength != MacLength)
        {
            return false;
        }

        if (payload[0] != Version || !keys.TryGetValue(payload[1], out var key))
        {
            return false;
        }

        var expected = HMACSHA256.HashData(key, payload.AsSpan(0, PayloadLength));
        if (!CryptographicOperations.FixedTimeEquals(expected, mac.AsSpan(0, MacLength)))
        {
            return false;
        }

        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(34, 8)));
        if (expiresAt <= timeProvider.GetUtcNow())
        {
            return false;
        }

        playbackToken = new PlaybackToken(
            new Guid(payload.AsSpan(2, 16)),
            new Guid(payload.AsSpan(18, 16)),
            expiresAt);
        return true;
    }
}
