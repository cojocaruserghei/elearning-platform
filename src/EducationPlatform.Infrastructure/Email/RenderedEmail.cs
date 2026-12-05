namespace EducationPlatform.Infrastructure.Email;

/// <summary>A rendered email: a one-line subject, an HTML body and a plain-text body.</summary>
public sealed record RenderedEmail(string Subject, string Html, string Text);
