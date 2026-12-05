namespace EducationPlatform.Infrastructure.Email;

/// <summary>Stored as <c>int</c>. Sent and Failed are final (spec 009 data-model.md).</summary>
public enum OutgoingEmailStatus
{
    Pending = 1,
    Sending = 2,
    Sent = 3,
    Failed = 4
}
