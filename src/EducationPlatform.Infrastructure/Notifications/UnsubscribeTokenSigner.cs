using System.Buffers.Text;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;

namespace EducationPlatform.Infrastructure.Notifications;

/// <summary>
/// Signs and verifies unsubscribe tokens (research R9): <c>base64url(version, keyId, userId)</c> + "." +
/// <c>base64url(HMAC-SHA256)</c>. The highest key ID signs; every configured key verifies. Tokens don't
/// expire. Tokens are never logged.
/// </summary>
public sealed class UnsubscribeTokenSigner
{
    public const byte Version = 1;

    private const int PayloadLength = 18;
    private const int MacLength = 32;

    private readonly Dictionary<byte, byte[]> keys;
    private readonly byte signingKeyId;

    public UnsubscribeTokenSigner(IOptions<NotificationSettings> options)
    {
        keys = [];

        foreach (var key in options.Value.Unsubscribe.Keys)
        {
            if (key.Id is >= 1 and <= 255 &&
                NotificationSettingsValidator.TryDecodeSecret(key.Secret, out var secret) &&
                secret.Length >= UnsubscribeKey.MinSecretBytes)
            {
                keys[(byte)key.Id] = secret;
            }
        }

        signingKeyId = keys.Count == 0 ? (byte)0 : keys.Keys.Max();
    }

    public string Sign(Guid userId)
    {
        if (signingKeyId == 0)
        {
            throw new InvalidOperationException("No unsubscribe signing key is configured.");
        }

        var payload = new byte[PayloadLength];
        payload[0] = Version;
        payload[1] = signingKeyId;
        userId.TryWriteBytes(payload.AsSpan(2));

        var mac = HMACSHA256.HashData(keys[signingKeyId], payload);

        return $"{Base64Url.EncodeToString(payload)}.{Base64Url.EncodeToString(mac)}";
    }

    public Guid? Verify(string? token)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 200)
        {
            return null;
        }

        var dot = token.IndexOf('.');
        if (dot <= 0 || dot != token.LastIndexOf('.'))
        {
            return null;
        }

        var payload = new byte[PayloadLength + 2];
        var mac = new byte[MacLength + 2];

        if (Base64Url.DecodeFromChars(token.AsSpan(0, dot), payload, out _, out var payloadLength) != System.Buffers.OperationStatus.Done ||
            Base64Url.DecodeFromChars(token.AsSpan(dot + 1), mac, out _, out var macLength) != System.Buffers.OperationStatus.Done ||
            payloadLength != PayloadLength ||
            macLength != MacLength)
        {
            return null;
        }

        if (payload[0] != Version || !keys.TryGetValue(payload[1], out var key))
        {
            return null;
        }

        var expected = HMACSHA256.HashData(key, payload.AsSpan(0, PayloadLength));
        if (!CryptographicOperations.FixedTimeEquals(expected, mac.AsSpan(0, MacLength)))
        {
            return null;
        }

        return new Guid(payload.AsSpan(2, 16));
    }
}
