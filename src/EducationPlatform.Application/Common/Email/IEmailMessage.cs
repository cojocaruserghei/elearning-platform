namespace EducationPlatform.Application.Common.Email;

/// <summary>
/// An email's model: a sealed record of display values only (strings, numbers, dates, absolute URLs).
/// Its public members are exposed to the templates in camelCase. Each type needs the nine template
/// files named after <see cref="TemplateName"/> (spec 009, contracts/email-outbox.md).
/// </summary>
public interface IEmailMessage
{
    static abstract string TemplateName { get; }
}
