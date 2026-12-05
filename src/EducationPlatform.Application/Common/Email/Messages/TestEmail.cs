namespace EducationPlatform.Application.Common.Email.Messages;

/// <summary>The Development-only test email (spec 009 research R11).</summary>
public sealed record TestEmail(string RecipientName) : IEmailMessage
{
    public static string TemplateName => "TestEmail";
}
