namespace EducationPlatform.Application.Common.Email;

/// <summary>The person an email goes to. The outbox trims and validates the address.</summary>
public sealed record EmailRecipient(string Address, string? DisplayName = null);
