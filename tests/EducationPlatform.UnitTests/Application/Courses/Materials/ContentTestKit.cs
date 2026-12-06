using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Interfaces;
using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Application.Enrollments.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using Moq;

namespace EducationPlatform.UnitTests.Application.Courses.Materials;

/// <summary>Shared setup for the spec 012 handler tests: a course, a caller and the access rule.</summary>
internal sealed class ContentTestKit
{
    public static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    public ContentTestKit(string role = "Teacher", bool owner = true, bool archived = false)
    {
        TeacherId = Guid.NewGuid();
        UserId = owner && role == "Teacher" ? TeacherId : Guid.NewGuid();
        Course = Course.Create("Chemistry", null, TeacherId, Now.AddDays(-10));
        if (archived)
        {
            Course.Archive(Now.AddDays(-1));
        }

        CurrentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        CurrentUser.SetupGet(x => x.UserId).Returns(UserId);
        CurrentUser.SetupGet(x => x.Roles).Returns([role]);
        CurrentUser.Setup(x => x.IsInRole(It.IsAny<string>())).Returns<string>(r => r == role);

        Courses.Setup(x => x.GetByIdAsync(Course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Course);
    }

    public Guid TeacherId { get; }

    public Guid UserId { get; }

    public Course Course { get; }

    public Mock<ICurrentUser> CurrentUser { get; } = new();

    public Mock<ICourseRepository> Courses { get; } = new();

    public Mock<IEnrollmentRepository> Enrollments { get; } = new();

    public Mock<IUnitOfWork> UnitOfWork { get; } = new();

    public FixedTimeProvider Time { get; } = new(Now);

    public CourseContentAccess Access => new(CurrentUser.Object, Courses.Object, Enrollments.Object);

    /// <summary>Gives the caller an enrollment in the course with <paramref name="status"/>.</summary>
    public ContentTestKit Enrolled(EnrollmentStatus status = EnrollmentStatus.Active)
    {
        var enrollment = Enrollment.Create(Course.Id, UserId, Now.AddDays(-5));
        if (status == EnrollmentStatus.Withdrawn)
        {
            enrollment.Withdraw(Now.AddDays(-1));
        }

        Enrollments
            .Setup(x => x.GetByCourseAndStudentAsync(Course.Id, UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);
        return this;
    }

    public void VerifySaved() =>
        UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);

    public void VerifyNotSaved() =>
        UnitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

    public static CourseMaterial Material(
        Guid courseId,
        ScanStatus status = ScanStatus.Clean,
        string? title = "Week 1",
        long size = 1000,
        Guid? uploadedBy = null)
    {
        var id = Guid.NewGuid();
        var material = CourseMaterial.Create(
            id,
            courseId,
            title,
            null,
            "week1.pdf",
            "application/pdf",
            size,
            $"courses/{courseId}/materials/{id}",
            uploadedBy ?? Guid.NewGuid(),
            Now.AddHours(-1));

        if (status == ScanStatus.Clean)
        {
            material.MarkClean(Now.AddMinutes(-50));
        }
        else if (status == ScanStatus.Infected)
        {
            material.MarkInfected(Now.AddMinutes(-50));
        }

        return material;
    }

    internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Current { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Current;
    }
}
