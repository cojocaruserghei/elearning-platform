namespace EducationPlatform.Infrastructure.Storage;

/// <summary>Guards prefix deletes, so a bug can never empty the bucket.</summary>
internal static class StoragePrefixes
{
    public static void Require(string prefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        if (!prefix.EndsWith('/') || prefix.Trim('/').Length == 0)
        {
            throw new ArgumentException("A delete prefix must name a folder and end with '/'.", nameof(prefix));
        }
    }
}
