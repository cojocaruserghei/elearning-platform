using EducationPlatform.Domain.Enums;

namespace EducationPlatform.Domain.Entities;

public sealed class Course
{
    private Course()
    {
    }

    private readonly List<CourseSession> _sessions = [];

    public Guid Id { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public Guid TeacherId { get; private set; }

    public CourseStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>The accepted cover upload's ID; null shows the placeholder (019 data-model.md).</summary>
    public Guid? CoverId { get; private set; }

    /// <summary>The cover upload being scanned, if any. A newer upload replaces it.</summary>
    public Guid? PendingCoverUploadId { get; private set; }

    public CourseCoverUploadStatus? CoverUploadStatus { get; private set; }

    // The pending crop area is stored as four columns (019 data-model.md).
    private int? _pendingCoverCropX;
    private int? _pendingCoverCropY;
    private int? _pendingCoverCropWidth;
    private int? _pendingCoverCropHeight;

    /// <summary>The crop area of the pending upload.</summary>
    public CoverCropArea? PendingCoverCrop =>
        _pendingCoverCropX is { } x &&
        _pendingCoverCropY is { } y &&
        _pendingCoverCropWidth is { } width &&
        _pendingCoverCropHeight is { } height
            ? CoverCropArea.Create(x, y, width, height)
            : null;

    public IReadOnlyCollection<CourseSession> Sessions => _sessions.AsReadOnly();

    public static Course Create(
        string title,
        string? description,
        Guid teacherId,
        DateTimeOffset createdAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (teacherId == Guid.Empty)
        {
            throw new ArgumentException(
                "A course must have an assigned teacher.",
                nameof(teacherId));
        }

        return new Course
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description?.Trim(),
            TeacherId = teacherId,
            Status = CourseStatus.Draft,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
    }

    public void UpdateDetails(
        string title,
        string? description,
        DateTimeOffset updatedAt)
    {
        EnsureNotArchived();
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        Title = title.Trim();
        Description = description?.Trim();
        UpdatedAt = updatedAt;
    }

    public void Publish(DateTimeOffset updatedAt)
    {
        if (Status != CourseStatus.Draft)
        {
            throw new InvalidOperationException(
                "Only draft courses can be published.");
        }

        Status = CourseStatus.Published;
        UpdatedAt = updatedAt;
    }

    public void Unpublish(DateTimeOffset updatedAt)
    {
        if (Status != CourseStatus.Published)
        {
            throw new InvalidOperationException(
                "Only published courses can be unpublished.");
        }

        Status = CourseStatus.Draft;
        UpdatedAt = updatedAt;
    }

    public void Archive(DateTimeOffset updatedAt)
    {
        EnsureNotArchived();

        Status = CourseStatus.Archived;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Moves the course to another teacher (FR-006b). Whether that user is an active Teacher is checked
    /// by the caller, because users live outside this entity. Sessions and enrollments stay with the course.
    /// </summary>
    public void ReassignTeacher(Guid teacherId, DateTimeOffset updatedAt)
    {
        EnsureNotArchived();

        if (teacherId == Guid.Empty)
        {
            throw new ArgumentException(
                "A course must have an assigned teacher.",
                nameof(teacherId));
        }

        // 027: the caller returns SameTeacher first; this guards against a change that changes nothing.
        if (teacherId == TeacherId)
        {
            throw new InvalidOperationException(
                "The course already has this teacher.");
        }

        TeacherId = teacherId;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Brings an archived course back to Draft. This is the only change allowed on an archived course.
    /// </summary>
    public void Restore(DateTimeOffset updatedAt)
    {
        if (Status != CourseStatus.Archived)
        {
            throw new InvalidOperationException(
                "Only archived courses can be restored.");
        }

        Status = CourseStatus.Draft;
        UpdatedAt = updatedAt;
    }

    /// <summary>
    /// Guards a hard delete: only a Draft course can be deleted. Whether it has content is checked
    /// by the caller, because sessions, enrollments and materials live outside this entity.
    /// </summary>
    public void EnsureCanBeDeleted()
    {
        if (Status != CourseStatus.Draft)
        {
            throw new InvalidOperationException(
                "Only draft courses can be deleted.");
        }
    }

    /// <summary>
    /// Starts a cover upload: it becomes the pending one, Scanning. Allowed in every status (019 research
    /// R8). Returns the pending upload it replaced, whose original must be deleted.
    /// </summary>
    public Guid? StartCoverUpload(Guid uploadId, CoverCropArea crop, DateTimeOffset updatedAt)
    {
        if (uploadId == Guid.Empty)
        {
            throw new ArgumentException("A cover upload needs an ID.", nameof(uploadId));
        }

        ArgumentNullException.ThrowIfNull(crop);

        var replaced = PendingCoverUploadId;
        PendingCoverUploadId = uploadId;
        SetPendingCrop(crop);
        CoverUploadStatus = CourseCoverUploadStatus.Scanning;
        UpdatedAt = updatedAt;
        return replaced;
    }

    /// <summary>
    /// Makes the pending upload the cover. Returns false and changes nothing when
    /// <paramref name="uploadId"/> is not the pending upload; otherwise gives the cover it replaced.
    /// </summary>
    public bool CompleteCoverUpload(Guid uploadId, DateTimeOffset updatedAt, out Guid? previousCoverId)
    {
        previousCoverId = null;
        if (uploadId == Guid.Empty || PendingCoverUploadId != uploadId)
        {
            return false;
        }

        previousCoverId = CoverId;
        CoverId = uploadId;
        ClearPending();
        CoverUploadStatus = null;
        UpdatedAt = updatedAt;
        return true;
    }

    /// <summary>
    /// Refuses the pending upload: the cover stays and the status becomes Rejected until the next upload or
    /// remove. Returns false and changes nothing when <paramref name="uploadId"/> is not the pending upload.
    /// </summary>
    public bool RejectCoverUpload(Guid uploadId, DateTimeOffset updatedAt)
    {
        if (uploadId == Guid.Empty || PendingCoverUploadId != uploadId)
        {
            return false;
        }

        ClearPending();
        CoverUploadStatus = CourseCoverUploadStatus.Rejected;
        UpdatedAt = updatedAt;
        return true;
    }

    /// <summary>
    /// Clears the cover, any pending upload and the status. Returns what was removed, so their files can be
    /// deleted (019 research R9).
    /// </summary>
    public (Guid? CoverId, Guid? PendingUploadId) RemoveCover(DateTimeOffset updatedAt)
    {
        var removed = (CoverId, PendingCoverUploadId);
        CoverId = null;
        ClearPending();
        CoverUploadStatus = null;
        UpdatedAt = updatedAt;
        return removed;
    }

    private void SetPendingCrop(CoverCropArea crop)
    {
        _pendingCoverCropX = crop.X;
        _pendingCoverCropY = crop.Y;
        _pendingCoverCropWidth = crop.Width;
        _pendingCoverCropHeight = crop.Height;
    }

    private void ClearPending()
    {
        PendingCoverUploadId = null;
        _pendingCoverCropX = null;
        _pendingCoverCropY = null;
        _pendingCoverCropWidth = null;
        _pendingCoverCropHeight = null;
    }

    private void EnsureNotArchived()
    {
        if (Status == CourseStatus.Archived)
        {
            throw new InvalidOperationException(
                "Archived courses cannot be modified.");
        }
    }
}
