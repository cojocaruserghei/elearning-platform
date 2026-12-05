using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

/// <summary>
/// An invitation to a course for one registered student or one email address (spec 008). Only the hash
/// of its token is stored (FR-007).
/// </summary>
public sealed class CourseInvitation
{
    public const int MinEmailLength = 3;
    public const int MaxEmailLength = 256;
    public const int TokenHashLength = 64;

    private CourseInvitation()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseId { get; private set; }

    /// <summary>The course's teacher when the invitation was sent (research R14).</summary>
    public Guid InvitedByTeacherId { get; private set; }

    /// <summary>Set for a registered student. Exactly one of this and <see cref="Email"/> is set (FR-003).</summary>
    public Guid? StudentId { get; private set; }

    /// <summary>Trimmed and lowercase. Set for an address without a Student account at send time.</summary>
    public string? Email { get; private set; }

    /// <summary>Lowercase hex SHA-256 of the token.</summary>
    public string TokenHash { get; private set; } = string.Empty;

    public InvitationStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When the invitation left Pending, whatever the reason.</summary>
    public DateTimeOffset? RespondedAt { get; private set; }

    public bool IsPending => Status == InvitationStatus.Pending;

    public static CourseInvitation CreateForStudent(
        Guid courseId,
        Guid invitedByTeacherId,
        Guid studentId,
        string tokenHash,
        DateTimeOffset createdAt)
    {
        if (studentId == Guid.Empty)
        {
            throw new ArgumentException("A student invitation must reference a student.", nameof(studentId));
        }

        return Create(courseId, invitedByTeacherId, studentId, null, tokenHash, createdAt);
    }

    public static CourseInvitation CreateForEmail(
        Guid courseId,
        Guid invitedByTeacherId,
        string email,
        string tokenHash,
        DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("An email invitation must have an address.", nameof(email));
        }

        if (email.Length is < MinEmailLength or > MaxEmailLength)
        {
            throw new ArgumentException(
                $"The address must be {MinEmailLength}-{MaxEmailLength} characters.",
                nameof(email));
        }

        if (email != email.Trim().ToLowerInvariant())
        {
            throw new ArgumentException("The address must be trimmed and lowercase.", nameof(email));
        }

        return Create(courseId, invitedByTeacherId, null, email, tokenHash, createdAt);
    }

    /// <summary>True when the invitation is for this user's ID or this normalized email.</summary>
    public bool IsFor(Guid userId, string? normalizedEmail) =>
        (StudentId is { } studentId && studentId == userId) ||
        (Email is not null && normalizedEmail is not null && Email == normalizedEmail);

    public void Accept(DateTimeOffset at) => Leave(InvitationStatus.Accepted, at);

    public void Decline(DateTimeOffset at) => Leave(InvitationStatus.Declined, at);

    public void Revoke(DateTimeOffset at) => Leave(InvitationStatus.Revoked, at);

    public void Expire(DateTimeOffset at) => Leave(InvitationStatus.Expired, at);

    private static CourseInvitation Create(
        Guid courseId,
        Guid invitedByTeacherId,
        Guid? studentId,
        string? email,
        string tokenHash,
        DateTimeOffset createdAt)
    {
        if (courseId == Guid.Empty)
        {
            throw new ArgumentException("An invitation must reference a course.", nameof(courseId));
        }

        if (invitedByTeacherId == Guid.Empty)
        {
            throw new ArgumentException("An invitation must record who sent it.", nameof(invitedByTeacherId));
        }

        if (!IsTokenHash(tokenHash))
        {
            throw new ArgumentException(
                $"The token hash must be {TokenHashLength} lowercase hex characters.",
                nameof(tokenHash));
        }

        return new CourseInvitation
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            InvitedByTeacherId = invitedByTeacherId,
            StudentId = studentId,
            Email = email,
            TokenHash = tokenHash,
            Status = InvitationStatus.Pending,
            CreatedAt = createdAt
        };
    }

    private static bool IsTokenHash(string? value) =>
        value is { Length: TokenHashLength } &&
        value.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f');

    private void Leave(InvitationStatus status, DateTimeOffset at)
    {
        if (Status != InvitationStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Only pending invitations can change; this one is {Status}.");
        }

        Status = status;
        RespondedAt = at;
    }
}
