using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.IntegrationTests.Catalog;
using Microsoft.AspNetCore.Identity;

namespace EducationPlatform.IntegrationTests.AdminDashboard;

/// <summary>Builds dashboard test data (028) straight through the DbContext.</summary>
internal sealed class AdminDashboardData
{
    private readonly EducationPlatformDbContext context;
    private readonly DateTimeOffset now;
    private readonly Dictionary<string, Guid> roles = [];

    public AdminDashboardData(EducationPlatformDbContext context, DateTimeOffset now)
    {
        this.context = context;
        this.now = now;

        foreach (var name in new[] { "Admin", "Teacher", "Student" })
        {
            var role = new IdentityRole<Guid>(name) { Id = Guid.NewGuid(), NormalizedName = name.ToUpperInvariant() };
            context.Roles.Add(role);
            roles[name] = role.Id;
        }

        Teacher = AddUser("Teacher", displayName: "Maria Popescu");
    }

    public ApplicationUser Teacher { get; }

    public ApplicationUser AddUser(
        string role,
        bool isActive = true,
        DateTimeOffset? createdAt = null,
        string displayName = "Test User")
    {
        var id = Guid.NewGuid();
        var user = new ApplicationUser
        {
            Id = id,
            UserName = $"{id:N}@example.test",
            Email = $"{id:N}@example.test",
            DisplayName = displayName,
            IsActive = isActive,
            CreatedAt = createdAt ?? now.AddYears(-3)
        };

        context.Users.Add(user);
        context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = id, RoleId = roles[role] });
        return user;
    }

    public ApplicationUser AddStudent(bool isActive = true, DateTimeOffset? createdAt = null) =>
        AddUser("Student", isActive, createdAt);

    public Course AddCourse(string title, CourseStatus status = CourseStatus.Published) =>
        CatalogData.AddCourse(context, Teacher.Id, title, status, now);

    public Enrollment Enroll(Course course, ApplicationUser student, DateTimeOffset? enrolledAt = null)
    {
        var enrollment = Enrollment.Create(course.Id, student.Id, enrolledAt ?? now.AddYears(-2));
        context.Enrollments.Add(enrollment);
        return enrollment;
    }

    /// <summary>Adds the course and that many new students enrolled in it.</summary>
    public Course AddCourseWithStudents(string title, int students)
    {
        var course = AddCourse(title);
        for (var index = 0; index < students; index++)
        {
            Enroll(course, AddStudent());
        }

        return course;
    }

    /// <summary>A recording still in progress; the caller finishes it.</summary>
    public SessionRecording AddRecording(Course course)
    {
        var session = CatalogData.AddSession(context, course.Id, "Week", now.AddDays(-5), CourseSessionStatus.Completed);
        var recordingId = Guid.NewGuid();
        var recording = SessionRecording.Start(
            session.Id,
            recordingId,
            $"recordings/{course.Id}/{session.Id}/{recordingId}/",
            $"EG_{recordingId:N}",
            now.AddDays(-5));

        context.SessionRecordings.Add(recording);
        return recording;
    }

    public SessionRecording AddReadyRecording(Course course, int seconds)
    {
        var recording = AddRecording(course);
        recording.Complete(recording.StorageKeyPrefix + "index.m3u8", seconds, 1000, now.AddDays(-4));
        return recording;
    }

    public CourseMaterial AddMaterial(Course course, long bytes, ScanStatus status = ScanStatus.Clean)
    {
        var id = Guid.NewGuid();
        var material = CourseMaterial.Create(
            id,
            course.Id,
            null,
            null,
            "notes.pdf",
            "application/pdf",
            bytes,
            $"materials/{course.Id}/{id}",
            Teacher.Id,
            now.AddDays(-3));

        if (status == ScanStatus.Clean)
        {
            material.MarkClean(now);
        }
        else if (status == ScanStatus.Infected)
        {
            material.MarkInfected(now);
        }

        context.CourseMaterials.Add(material);
        return material;
    }
}
