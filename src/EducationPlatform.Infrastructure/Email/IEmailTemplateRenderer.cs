namespace EducationPlatform.Infrastructure.Email;

/// <summary>Renders a stored email. Throws <see cref="EmailRenderException"/> when it can't.</summary>
public interface IEmailTemplateRenderer
{
    RenderedEmail Render(string template, string language, string modelJson, string? unsubscribeUrl);
}
