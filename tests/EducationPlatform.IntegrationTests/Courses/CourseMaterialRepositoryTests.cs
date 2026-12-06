using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence.Repositories;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>Spec 012 data-model.md, research R5: lists, usage and the quota race.</summary>
[Collection(PostgresCollection.Name)]
public sealed class CourseMaterialRepositoryTests(PostgresFixture fixture)
{
    [Fact]
    public async Task List_NewestFirst_AndCleanOnlyForStudents()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        var other = ContentData.AddCourse(context, teacher.Id);
        var old = ContentData.AddMaterial(context, course.Id, teacher.Id, uploadedAt: ContentData.Now.AddHours(-2));
        var pending = ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Pending, uploadedAt: ContentData.Now.AddHours(-1));
        var infected = ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Infected);
        ContentData.AddMaterial(context, other.Id, teacher.Id);
        await context.SaveChangesAsync();

        var repository = new CourseMaterialRepository(context);
        var all = await repository.ListAsync(course.Id, cleanOnly: false);
        var clean = await repository.ListAsync(course.Id, cleanOnly: true);

        Assert.Equal([infected.Id, pending.Id, old.Id], all.Select(material => material.Id));
        Assert.Equal([old.Id], clean.Select(material => material.Id));
    }

    [Fact]
    public async Task Usage_CountsPendingAndCleanOnly()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Clean, size: 100);
        ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Pending, size: 20);
        ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Infected, size: 5000);
        await context.SaveChangesAsync();

        Assert.Equal(120, await new CourseMaterialRepository(context).GetUsageBytesAsync(course.Id));
    }

    [Fact]
    public async Task GetById_InAnotherCourse_ReturnsNull()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        var other = ContentData.AddCourse(context, teacher.Id);
        var material = ContentData.AddMaterial(context, course.Id, teacher.Id);
        await context.SaveChangesAsync();

        var repository = new CourseMaterialRepository(context);

        Assert.NotNull(await repository.GetByIdAsync(course.Id, material.Id));
        Assert.Null(await repository.GetByIdAsync(other.Id, material.Id));
    }

    [Fact]
    public async Task ListPendingOlderThan_ReturnsOldPendingOnly_OldestFirst()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        var oldest = ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Pending, uploadedAt: ContentData.Now.AddHours(-3));
        var older = ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Pending, uploadedAt: ContentData.Now.AddHours(-2));
        ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Pending, uploadedAt: ContentData.Now);
        ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Clean, uploadedAt: ContentData.Now.AddHours(-5));
        await context.SaveChangesAsync();

        var repository = new CourseMaterialRepository(context);

        var found = await repository.ListPendingOlderThanAsync(ContentData.Now.AddMinutes(-10), 10);
        var limited = await repository.ListPendingOlderThanAsync(ContentData.Now.AddMinutes(-10), 1);

        Assert.Equal([oldest.Id, older.Id], found.Select(material => material.Id));
        Assert.Equal([oldest.Id], limited.Select(material => material.Id));
    }

    [Fact]
    public async Task ReserveQuota_OutsideTransaction_Throws()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new CourseMaterialRepository(context).ReserveQuotaAsync(Guid.NewGuid(), 1, 10));
    }

    [Fact]
    public async Task ReserveQuota_TwoUploadsForTheLastSpace_ExactlyOneFits()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        Guid courseId;
        Guid teacherId;

        await using (var setup = PostgresFixture.CreateDbContext(connectionString))
        {
            var teacher = ContentData.AddUser(setup);
            var course = ContentData.AddCourse(setup, teacher.Id);
            ContentData.AddMaterial(setup, course.Id, teacher.Id, size: 900);
            await setup.SaveChangesAsync();
            courseId = course.Id;
            teacherId = teacher.Id;
        }

        // Quota 1000, 900 used: each upload of 80 fits alone, both together don't.
        var firstHasLock = new TaskCompletionSource();
        var results = await Task.WhenAll(
            UploadAsync(holdLock: true),
            UploadAfterAsync(firstHasLock.Task));

        Assert.Equal(1, results.Count(fits => fits));

        await using var check = PostgresFixture.CreateDbContext(connectionString);
        Assert.Equal(980, await new CourseMaterialRepository(check).GetUsageBytesAsync(courseId));
        return;

        async Task<bool> UploadAfterAsync(Task signal)
        {
            await signal;
            return await UploadAsync(holdLock: false);
        }

        async Task<bool> UploadAsync(bool holdLock)
        {
            await using var context = PostgresFixture.CreateDbContext(connectionString);
            var repository = new CourseMaterialRepository(context);

            return await context.ExecuteInTransactionAsync(async ct =>
            {
                var fits = await repository.ReserveQuotaAsync(courseId, 80, 1000, ct);
                if (holdLock)
                {
                    firstHasLock.SetResult();

                    // Keep the lock while the other upload starts and waits for it.
                    await Task.Delay(TimeSpan.FromSeconds(1), ct);
                }

                if (fits)
                {
                    ContentData.AddMaterial(context, courseId, teacherId, ScanStatus.Pending, size: 80);
                    await context.SaveChangesAsync(ct);
                }

                return fits;
            });
        }
    }
}
