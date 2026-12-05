namespace EducationPlatform.Infrastructure.Email;

/// <summary>
/// A template is missing or invalid, or the stored model can't be read. Retrying can't fix it, so the
/// processor treats it as a permanent failure (spec 009 research R4, R5).
/// </summary>
public sealed class EmailRenderException(string message, Exception? innerException = null)
    : Exception(message, innerException);
