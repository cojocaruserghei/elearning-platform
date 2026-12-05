namespace EducationPlatform.Application.Common.Email;

/// <summary>
/// <paramref name="Language"/> picks the template (normalized by <see cref="EmailLanguages"/>).
/// <paramref name="UnsubscribeUrl"/>, when set, adds the List-Unsubscribe headers and the footer link.
/// <paramref name="UnsubscribePageUrl"/>, set only with it, replaces it in the footer link (011 research
/// R10: the header URL is a one-click POST endpoint, the footer opens a page).
/// </summary>
public sealed record EmailOptions(
    string? Language = null,
    Uri? UnsubscribeUrl = null,
    Uri? UnsubscribePageUrl = null);
