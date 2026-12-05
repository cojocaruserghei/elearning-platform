using EducationPlatform.Domain.Entities;
using EducationPlatform.Infrastructure.Identity;
using EducationPlatform.Infrastructure.Persistence;

namespace EducationPlatform.IntegrationTests.Notifications;

/// <summary>Users, courses, sessions and enrollments for the notification tests.</summary>
public static class NotificationSeed
{
    public static async Task<ApplicationUser> UserAsync(string connectionString, string name, bool isActive = true)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = $"{name}-{Guid.NewGuid():N}",
            NormalizedUserName = $"{name}-{Guid.NewGuid():N}".ToUpperInvariant(),
            Email = $"{name.ToLowerInvariant()}-{Guid.NewGuid():N}@example.test",
            DisplayName = name,
            IsActive = isActive,
        };

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    public static async Task<Course> PublishedCourseAsync(
        string connectionString, Guid teacherId, DateTimeOffset now, string title = "Algebra")
    {
        var course = Course.Create(title, null, teacherId, now.AddDays(-30));
        course.Publish(now.AddDays(-29));

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        context.Courses.Add(course);
        await context.SaveChangesAsync();
        return course;
    }

    public static async Task<Enrollment> EnrollAsync(
        string connectionString, Guid courseId, Guid studentId, DateTimeOffset now, bool withdrawn = false)
    {
        var enrollment = Enrollment.Create(courseId, studentId, now.AddDays(-20));
        if (withdrawn)
        {
            enrollment.Withdraw(now.AddDays(-1));
        }

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        context.Enrollments.Add(enrollment);
        await context.SaveChangesAsync();
        return enrollment;
    }

    public static async Task<CourseSession> SessionAsync(
        string connectionString, Guid courseId, DateTimeOffset startsAt, string title = "Lesson", Action<CourseSession>? change = null)
    {
        var session = CourseSession.Create(courseId, title, null, startsAt, startsAt.AddHours(1), startsAt.AddDays(-10));
        change?.Invoke(session);

        await using var context = PostgresFixture.CreateDbContext(connectionString);
        context.CourseSessions.Add(session);
        await context.SaveChangesAsync();
        return session;
    }

    public static async Task SaveAsync(string connectionString, Func<EducationPlatformDbContext, Task> change)
    {
        await using var context = PostgresFixture.CreateDbContext(connectionString);
        await change(context);
        await context.SaveChangesAsync();
    }
}
