using EducationPlatform.Application.Common.Jobs;
using EducationPlatform.Application.Courses.Materials.Jobs;
using EducationPlatform.Application.Notifications.Interfaces;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.Infrastructure.Scanning;
using EducationPlatform.IntegrationTests.Courses;
using EducationPlatform.IntegrationTests.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EducationPlatform.IntegrationTests.Scanning;

/// <summary>
/// A real ClamAV on localhost:3310 (<c>docker compose up -d clamav</c>) finds the EICAR test file, and the
/// scan job then marks the material Infected and deletes its object (spec 012 SC-002, research R6).
/// </summary>
[Trait("Category", "RequiresClamAv")]
[Collection(PostgresCollection.Name)]
public sealed class ClamAvEicarTests(PostgresFixture postgres, RustFsFixture storage) : IClassFixture<RustFsFixture>
{
    // Kept reversed so this file and its build output never hold the EICAR string itself.
    private const string ReversedEicar = @"*H+H$!ELIF-TSET-SURIVITNA-DRADNATS-RACIE$}7)CC7)^P(45XZP\4[PA@%P!O5X";

    private static byte[] Eicar() => System.Text.Encoding.ASCII.GetBytes(ReversedEicar.Reverse().ToArray());

    private static readonly ClamAvScanner Scanner = new(Options.Create(new ClamAvOptions
    {
        Host = "localhost",
        Port = 3310,
        TimeoutSeconds = 60
    }));

    [Fact]
    public async Task Scanner_FindsEicar_AndPassesACleanPdf()
    {
        var infected = await Scanner.ScanAsync(new MemoryStream(Eicar()), CancellationToken.None);
        var clean = await Scanner.ScanAsync(new MemoryStream("%PDF-1.7\n%%EOF\n"u8.ToArray()), CancellationToken.None);

        Assert.False(infected.IsClean);
        Assert.Contains("Eicar", infected.Signature, StringComparison.OrdinalIgnoreCase);
        Assert.True(clean.IsClean);
    }

    [Fact]
    public async Task ScanJob_OnAStoredEicarMaterial_MarksItInfectedAndDeletesTheObject()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        Guid materialId;
        string key;
        await using (var setup = PostgresFixture.CreateDbContext(connectionString))
        {
            var teacher = ContentData.AddUser(setup);
            var course = ContentData.AddCourse(setup, teacher.Id);
            var material = ContentData.AddMaterial(setup, course.Id, teacher.Id, ScanStatus.Pending, size: Eicar().Length);
            await setup.SaveChangesAsync();
            (materialId, key) = (material.Id, material.StorageKey);
        }

        await storage.Storage.PutAsync(key, new MemoryStream(Eicar()), "application/pdf", CancellationToken.None);

        var jobs = new RecordingScheduler();
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var handler = new ScanCourseMaterialJobHandler(
                new CourseMaterialRepository(context),
                new CourseRepository(context),
                storage.Storage,
                Scanner,
                jobs,
                new NoNotifier(),
                context,
                TimeProvider.System,
                new ClassroomMessageRepository(context),
                new NoOpClassroomNotifier(),
                NullLogger<ScanCourseMaterialJobHandler>.Instance);

            await handler.HandleAsync(new ScanCourseMaterialJob(materialId), CancellationToken.None);
        }

        await using (var check = PostgresFixture.CreateDbContext(connectionString))
        {
            var stored = await check.CourseMaterials.SingleAsync(m => m.Id == materialId);
            Assert.Equal(ScanStatus.Infected, stored.ScanStatus);
            Assert.NotNull(stored.ScannedAt);
        }

        var delete = Assert.IsType<DeleteStoredFileJob>(Assert.Single(jobs.Enqueued));
        await new DeleteStoredFileJobHandler(storage.Storage).HandleAsync(delete, CancellationToken.None);
        await Assert.ThrowsAsync<FileNotFoundException>(() => storage.Storage.OpenReadAsync(key, CancellationToken.None));
    }

    private sealed class RecordingScheduler : IJobScheduler
    {
        public List<IJob> Enqueued { get; } = [];

        public void Enqueue<TJob>(TJob job)
            where TJob : IJob =>
            Enqueued.Add(job);

        public void Schedule<TJob>(TJob job, DateTimeOffset runAt)
            where TJob : IJob =>
            Enqueued.Add(job);
    }

    private sealed class NoNotifier : ICourseContentNotifier
    {
        public Task MaterialAddedAsync(Course course, CourseMaterial material, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task MaterialRejectedAsync(Course course, CourseMaterial material, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task FaqUpdatedAsync(Course course, CourseFaqItem item, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
