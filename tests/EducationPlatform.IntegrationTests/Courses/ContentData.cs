using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>Rows for the spec 012 integration tests.</summary>
internal static class ContentData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);

    public static ApplicationUser AddUser(EducationPlatformDbContext context)
    {
        var id = Guid.NewGuid();
        var user = new ApplicationUser
        {
            Id = id,
            UserName = $"user-{id:N}@example.test",
            Email = $"user-{id:N}@example.test",
            DisplayName = "User"
        };

        context.Users.Add(user);
        return user;
    }

    public static Course AddCourse(EducationPlatformDbContext context, Guid teacherId)
    {
        var course = Course.Create("Chemistry", null, teacherId, Now.AddDays(-10));
        context.Courses.Add(course);
        return course;
    }

    public static CourseMaterial AddMaterial(
        EducationPlatformDbContext context,
        Guid courseId,
        Guid uploadedById,
        ScanStatus status = ScanStatus.Clean,
        long size = 1000,
        DateTimeOffset? uploadedAt = null)
    {
        var id = Guid.NewGuid();
        var material = CourseMaterial.Create(
            id,
            courseId,
            null,
            null,
            "file.pdf",
            "application/pdf",
            size,
            $"courses/{courseId}/materials/{id}",
            uploadedById,
            uploadedAt ?? Now);

        if (status == ScanStatus.Clean)
        {
            material.MarkClean(Now);
        }
        else if (status == ScanStatus.Infected)
        {
            material.MarkInfected(Now);
        }

        context.CourseMaterials.Add(material);
        return material;
    }
}
