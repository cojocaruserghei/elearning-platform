namespace EducationPlatform.Infrastructure.Storage;

/// <summary>The bucket CORS rule for HLS playback (spec 013 research R7, docs/session-recordings.md).</summary>
internal static class StorageCors
{
    public const int MaxAgeSeconds = 600;
}
