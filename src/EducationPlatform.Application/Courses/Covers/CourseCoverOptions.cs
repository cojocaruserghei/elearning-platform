namespace EducationPlatform.Application.Courses.Covers;

/// <summary>
/// The course cover settings, section <c>CourseCovers</c> (019 data-model.md): <see cref="SignedLinkMinutes"/>,
/// <see cref="PublicCacheSeconds"/> and <see cref="PendingRescanAfterMinutes"/>. Infrastructure validates
/// them on start.
/// </summary>
public sealed class CourseCoverOptions
{
    public const string SectionName = "CourseCovers";

    /// <summary>data-model.md <c>CourseCoverOptions.SignedLinkMinutes</c>: Draft and Archived cover links.</summary>
    public int SignedLinkMinutes { get; set; } = 60;

    /// <summary>data-model.md <c>CourseCoverOptions.PublicCacheSeconds</c>: the public route's max-age (FR-011).</summary>
    public int PublicCacheSeconds { get; set; } = 86_400;

    /// <summary>data-model.md <c>CourseCoverOptions.PendingRescanAfterMinutes</c>: the sweep threshold.</summary>
    public int PendingRescanAfterMinutes { get; set; } = 10;
}
