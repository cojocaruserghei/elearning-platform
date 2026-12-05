using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace EducationPlatform.Application.CourseInvitations;

/// <summary>
/// Invitation tokens (research R2): 32 random bytes as base64url without padding, stored only as the
/// lowercase hex SHA-256 of the token text (FR-007).
/// </summary>
public static class InvitationTokens
{
    public const int TokenBytes = 32;

    /// <summary>The length of a token: 32 bytes in base64url without padding.</summary>
    public const int TokenLength = 43;

    public static (string Token, string Hash) Create()
    {
        Span<byte> bytes = stackalloc byte[TokenBytes];
        RandomNumberGenerator.Fill(bytes);

        var token = Base64Url.EncodeToString(bytes);

        return (token, Hash(token));
    }

    public static string Hash(string token)
    {
        ArgumentNullException.ThrowIfNull(token);

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    /// <summary>
    /// True for 43 base64url characters. Anything else is rejected before a database lookup (research R2).
    /// </summary>
    public static bool IsWellFormed(string? token) =>
        token is { Length: TokenLength } &&
        token.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
}
