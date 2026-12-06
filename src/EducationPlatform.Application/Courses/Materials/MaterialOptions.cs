namespace EducationPlatform.Application.Courses.Materials;

/// <summary>
/// Limits for course materials (spec 012 FR-003, FR-004, FR-007). The quota comes from
/// <c>Storage:CourseQuotaBytes</c>; the rest is fixed by the spec.
/// </summary>
public sealed class MaterialOptions
{
    public const long DefaultQuotaBytes = 1024L * 1024 * 1024;

    public static readonly TimeSpan DownloadLifetime = TimeSpan.FromMinutes(5);

    /// <summary>Allowed extensions (lowercase, no dot) and the content type stored for each (research R4).</summary>
    public static readonly IReadOnlyDictionary<string, string> AllowedTypes =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["pdf"] = "application/pdf",
            ["doc"] = "application/msword",
            ["docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ["xls"] = "application/vnd.ms-excel",
            ["xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ["ppt"] = "application/vnd.ms-powerpoint",
            ["pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ["png"] = "image/png",
            ["jpg"] = "image/jpeg",
            ["jpeg"] = "image/jpeg",
            ["gif"] = "image/gif",
            ["webp"] = "image/webp"
        };

    public long QuotaBytes { get; init; } = DefaultQuotaBytes;
}
