using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;
using Npgsql;

namespace EducationPlatform.IntegrationTests.Catalog;

/// <summary>Builds catalog test data straight through the DbContext.</summary>
internal static class CatalogData
{
    public static ApplicationUser AddTeacher(EducationPlatformDbContext context, string displayName = "Maria Popescu")
    {
        var teacher = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"teacher-{Guid.NewGuid():N}@example.test",
            Email = $"teacher-{Guid.NewGuid():N}@example.test",
            DisplayName = displayName
        };

        context.Users.Add(teacher);
        return teacher;
    }

    public static Course AddCourse(
        EducationPlatformDbContext context,
        Guid teacherId,
        string title,
        CourseStatus status,
        DateTimeOffset now,
        string? description = null,
        DateTimeOffset? createdAt = null)
    {
        var course = Course.Create(title, description, teacherId, createdAt ?? now.AddDays(-30));

        if (status is CourseStatus.Published or CourseStatus.Archived)
        {
            course.Publish(now.AddDays(-29));
        }

        if (status == CourseStatus.Archived)
        {
            course.Archive(now.AddDays(-28));
        }

        context.Courses.Add(course);
        return course;
    }

    public static CourseSession AddSession(
        EducationPlatformDbContext context,
        Guid courseId,
        string title,
        DateTimeOffset startsAt,
        CourseSessionStatus status = CourseSessionStatus.Scheduled,
        string? description = null)
    {
        var session = CourseSession.Create(
            courseId,
            title,
            description,
            startsAt,
            startsAt.AddHours(1),
            startsAt.AddDays(-40));

        if (status is CourseSessionStatus.Live or CourseSessionStatus.Completed)
        {
            session.Start(startsAt);
        }

        if (status == CourseSessionStatus.Completed)
        {
            session.Complete(startsAt.AddHours(1));
        }

        if (status == CourseSessionStatus.Cancelled)
        {
            session.Cancel(startsAt.AddDays(-1), "Teacher is ill");
        }

        context.CourseSessions.Add(session);
        return session;
    }

    /// <summary>Closes the idle connections of a per-test database so the shared container doesn't run out.</summary>
    public static void ClearPool(string connectionString)
    {
        using var connection = new NpgsqlConnection(connectionString);
        NpgsqlConnection.ClearPool(connection);
    }
}
