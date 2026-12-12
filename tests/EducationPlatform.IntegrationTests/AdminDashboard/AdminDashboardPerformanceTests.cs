using System.Diagnostics;
using EducationPlatform.Application.AdminDashboard;
using EducationPlatform.Application.AdminDashboard.Models;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Catalog;
using Microsoft.EntityFrameworkCore;

namespace EducationPlatform.IntegrationTests.AdminDashboard;

/// <summary>028 SC-002: 1,000 courses, 10,000 students and 100,000 enrollments, at most 3 seconds a section.</summary>
[Collection(PostgresCollection.Name)]
public sealed class AdminDashboardPerformanceTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(3);

    [Fact]
    public async Task EverySection_AnswersWithinThreeSeconds()
    {
        var connectionString = await fixture.CreateDatabaseAsync();

        try
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var data = new AdminDashboardData(context, Now);
            await context.SaveChangesAsync();
            await SeedAsync(context.Database, data.Teacher.Id);

            var repository = new AdminDashboardReadRepository(context);
            var starts = TrendPeriods.Build(TrendRange.Last12Months, Now, TimeZoneInfo.Utc)
                .Select(period => period.StartsAt)
                .ToArray();

            var counts = await TimedAsync(() => repository.GetCountsAsync());
            Assert.Equal((1000, 10_000), (counts.PublishedCourses, counts.ActiveStudents));

            var perCourse = await TimedAsync(async () =>
            {
                await repository.GetTopCoursesAsync(5);
                return await repository.GetActiveEnrollmentCountsAsync();
            });
            Assert.Equal(100_000, perCourse.Sum());

            var trend = await TimedAsync(() => repository.GetTrendCountsAsync(starts));
            Assert.NotEmpty(trend.Enrollments);
        }
        finally
        {
            CatalogData.ClearPool(connectionString);
        }
    }

    private static async Task<T> TimedAsync<T>(Func<Task<T>> read)
    {
        var watch = Stopwatch.StartNew();
        var result = await read();

        Assert.True(watch.Elapsed < Limit, $"Took {watch.Elapsed.TotalSeconds:F1} s.");
        return result;
    }

    /// <summary>Ten enrollments for each student, spread over the courses and the last year.</summary>
    private static async Task SeedAsync(
        Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade database,
        Guid teacherId)
    {
        var now = Now.UtcDateTime;

        await database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Courses" ("Id", "Title", "TeacherId", "Status", "CreatedAt", "UpdatedAt")
            SELECT md5('course' || n)::uuid, 'Course ' || n, {teacherId}, 2, {now}, {now}
            FROM generate_series(0, 999) n
            """);

        await database.ExecuteSqlAsync(
            $"""
            INSERT INTO "AspNetUsers" ("Id", "UserName", "DisplayName", "IsActive", "CreatedAt",
                "EmailConfirmed", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
            SELECT md5('student' || n)::uuid, 'student' || n, 'Student ' || n, true, {now} - (n % 365) * interval '1 day',
                true, false, false, false, 0
            FROM generate_series(0, 9999) n
            """);

        await database.ExecuteSqlAsync(
            $"""
            INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
            SELECT md5('student' || n)::uuid, (SELECT "Id" FROM "AspNetRoles" WHERE "NormalizedName" = 'STUDENT')
            FROM generate_series(0, 9999) n
            """);

        await database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Enrollments" ("Id", "CourseId", "StudentId", "Status", "EnrolledAt")
            SELECT gen_random_uuid(), md5('course' || ((s + c * 100) % 1000))::uuid, md5('student' || s)::uuid, 1,
                {now} - ((s + c) % 365) * interval '1 day'
            FROM generate_series(0, 9999) s, generate_series(0, 9) c
            """);
    }
}
