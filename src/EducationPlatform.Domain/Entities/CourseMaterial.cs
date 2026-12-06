using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

/// <summary>
/// A file attached to a course (spec 012). The bytes live in file storage under
/// <see cref="StorageKey"/>; this row holds what the API needs to list, check and sign it.
/// </summary>
public sealed class CourseMaterial
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 1000;
    public const int MaxFileNameLength = 255;
    public const int MaxContentTypeLength = 200;
    public const int MaxStorageKeyLength = 300;
    public const long MaxSizeBytes = 25L * 1024 * 1024;

    private CourseMaterial()
    {
    }

    public Guid Id { get; private set; }

    public Guid CourseId { get; private set; }

    public string? Title { get; private set; }

    public string? Description { get; private set; }

    /// <summary>The uploaded name after <see cref="SanitizeFileName"/>. Shown as text only.</summary>
    public string FileName { get; private set; } = string.Empty;

    /// <summary>The canonical MIME type of the extension, never the browser's header.</summary>
    public string ContentType { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    public string StorageKey { get; private set; } = string.Empty;

    public ScanStatus ScanStatus { get; private set; }

    public Guid UploadedById { get; private set; }

    public DateTimeOffset UploadedAt { get; private set; }

    public DateTimeOffset? ScannedAt { get; private set; }

    /// <summary>Pending and Clean files use quota; Infected ones were deleted (FR-004).</summary>
    public bool CountsTowardQuota => ScanStatus != ScanStatus.Infected;

    /// <summary>The title when set, otherwise the file name. Used in notifications.</summary>
    public string DisplayName => Title ?? FileName;

    public static CourseMaterial Create(
        Guid id,
        Guid courseId,
        string? title,
        string? description,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey,
        Guid uploadedById,
        DateTimeOffset uploadedAt)
    {
        RequireId(id, nameof(id));
        RequireId(courseId, nameof(courseId));
        RequireId(uploadedById, nameof(uploadedById));

        var cleanTitle = Optional(title, MaxTitleLength, nameof(title));
        var cleanDescription = Optional(description, MaxDescriptionLength, nameof(description));

        var cleanFileName = SanitizeFileName(fileName);
        if (cleanFileName is null)
        {
            throw new ArgumentException("The file name is empty after cleaning.", nameof(fileName));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        if (contentType.Length > MaxContentTypeLength)
        {
            throw new ArgumentException(
                $"The content type must be at most {MaxContentTypeLength} characters.",
                nameof(contentType));
        }

        if (sizeBytes is < 1 or > MaxSizeBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sizeBytes),
                $"The size must be 1 to {MaxSizeBytes} bytes.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
        if (storageKey.Length > MaxStorageKeyLength)
        {
            throw new ArgumentException(
                $"The storage key must be at most {MaxStorageKeyLength} characters.",
                nameof(storageKey));
        }

        return new CourseMaterial
        {
            Id = id,
            CourseId = courseId,
            Title = cleanTitle,
            Description = cleanDescription,
            FileName = cleanFileName,
            ContentType = contentType,
            SizeBytes = sizeBytes,
            StorageKey = storageKey,
            ScanStatus = ScanStatus.Pending,
            UploadedById = uploadedById,
            UploadedAt = uploadedAt
        };
    }

    public void MarkClean(DateTimeOffset scannedAt)
    {
        EnsurePending();
        ScanStatus = ScanStatus.Clean;
        ScannedAt = scannedAt;
    }

    public void MarkInfected(DateTimeOffset scannedAt)
    {
        EnsurePending();
        ScanStatus = ScanStatus.Infected;
        ScannedAt = scannedAt;
    }

    /// <summary>
    /// Keeps the last path segment, removes control characters and trims, then cuts to
    /// <see cref="MaxFileNameLength"/> keeping the extension (research R9). Null when nothing usable is
    /// left (empty, <c>.</c> or <c>..</c>).
    /// </summary>
    public static string? SanitizeFileName(string? fileName)
    {
        if (fileName is null)
        {
            return null;
        }

        var lastSeparator = fileName.LastIndexOfAny(['/', '\\']);
        var name = lastSeparator >= 0 ? fileName[(lastSeparator + 1)..] : fileName;

        name = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();

        if (name.Length == 0 || name.Trim('.').Length == 0)
        {
            return null;
        }

        if (name.Length > MaxFileNameLength)
        {
            var dot = name.LastIndexOf('.');
            var extension = dot > 0 && name.Length - dot <= 16 ? name[dot..] : string.Empty;
            name = name[..(MaxFileNameLength - extension.Length)].TrimEnd() + extension;
        }

        return name;
    }

    private void EnsurePending()
    {
        if (ScanStatus != ScanStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending material can get a scan result.");
        }
    }

    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("The ID is required.", name);
        }
    }

    private static string? Optional(string? value, int maxLength, string name)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"The value must be at most {maxLength} characters.", name);
        }

        return trimmed;
    }
}
