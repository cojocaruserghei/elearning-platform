namespace EducationPlatform.Infrastructure.Identity;

/// <summary>
/// A refresh token kept on the server so it can be revoked (005 FR-006a). Only a SHA-256 hash of
/// the token is stored. <see cref="SecurityStamp"/> is the user's stamp when the token was issued:
/// once the stamp changes (roles or status changed, FR-006) the token stops working.
/// </summary>
public sealed class RefreshToken
{
    public const int TokenHashLength = 64;

    private RefreshToken()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public string SecurityStamp { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Set when the token is used for a refresh (rotation) or by logout.</summary>
    public DateTimeOffset? RevokedAt { get; private set; }

    public static RefreshToken Create(
        Guid userId,
        string tokenHash,
        string securityStamp,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TokenHash = tokenHash,
            SecurityStamp = securityStamp,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt
        };
}
