using EducationPlatform.Application.Common.Interfaces;
using EducationPlatform.Application.Courses.Materials;
using EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetCourseMaterials;
using EducationPlatform.Application.Courses.Materials.UseCases.Queries.GetMaterialDownload;
using EducationPlatform.Application.Courses.Services;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;

namespace EducationPlatform.IntegrationTests.Courses;

/// <summary>
/// SC-002 against real repositories: students never see or download a Pending or Infected material.
/// The scan status is seeded; T049 (<c>ClamAvEicarTests</c>) covers real scanning.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class MaterialAccessTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Student_SeesOnlyCleanMaterials_AndCannotDownloadTheOthers()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var student = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        context.Enrollments.Add(Enrollment.Create(course.Id, student.Id, ContentData.Now.AddDays(-1)));
        var clean = ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Clean);
        var infected = ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Infected);
        var pending = ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Pending);
        await context.SaveChangesAsync();

        var storage = new LinkOnlyStorage();
        var asStudent = new Handlers(context, new FixedUser(student.Id, "Student"), storage);

        var list = await asStudent.ListAsync(course.Id);
        Assert.True(list.Succeeded);
        Assert.Equal([clean.Id], list.Materials.Select(m => m.Id));
        Assert.Null(list.Usage);

        Assert.Equal(GetMaterialDownloadError.NotFound, (await asStudent.DownloadAsync(course.Id, infected.Id)).Error);
        Assert.Equal(GetMaterialDownloadError.NotFound, (await asStudent.DownloadAsync(course.Id, pending.Id)).Error);
        Assert.True((await asStudent.DownloadAsync(course.Id, clean.Id)).Succeeded);
        Assert.Equal([clean.StorageKey], storage.Requested);
    }

    [Fact]
    public async Task Teacher_SeesEveryStatus_ButCanDownloadOnlyClean()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Clean, size: 300);
        var infected = ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Infected, size: 500);
        ContentData.AddMaterial(context, course.Id, teacher.Id, ScanStatus.Pending, size: 200);
        await context.SaveChangesAsync();

        var asTeacher = new Handlers(context, new FixedUser(teacher.Id, "Teacher"), new LinkOnlyStorage());

        var list = await asTeacher.ListAsync(course.Id);
        Assert.Equal(3, list.Materials.Count);
        Assert.Equal(500, list.Usage!.UsedBytes);
        Assert.Equal(
            GetMaterialDownloadError.NotAvailable,
            (await asTeacher.DownloadAsync(course.Id, infected.Id)).Error);
    }

    [Fact]
    public async Task NotEnrolledStudent_GetsNotFound()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var teacher = ContentData.AddUser(context);
        var stranger = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        var clean = ContentData.AddMaterial(context, course.Id, teacher.Id);
        await context.SaveChangesAsync();

        var asStranger = new Handlers(context, new FixedUser(stranger.Id, "Student"), new LinkOnlyStorage());

        Assert.Equal(GetCourseMaterialsError.NotFound, (await asStranger.ListAsync(course.Id)).Error);
        Assert.Equal(GetMaterialDownloadError.NotFound, (await asStranger.DownloadAsync(course.Id, clean.Id)).Error);
    }

    private sealed class Handlers(EducationPlatformDbContext context, ICurrentUser user, IFileStorage storage)
    {
        private readonly CourseContentAccess access =
            new(user, new CourseRepository(context), new EnrollmentRepository(context));

        private readonly CourseMaterialRepository materials = new(context);

        public Task<GetCourseMaterialsResult> ListAsync(Guid courseId) =>
            new GetCourseMaterialsQueryHandler(access, materials, new MaterialOptions())
                .Handle(new GetCourseMaterialsQuery(courseId), CancellationToken.None);

        public Task<GetMaterialDownloadResult> DownloadAsync(Guid courseId, Guid materialId) =>
            new GetMaterialDownloadQueryHandler(access, materials, storage)
                .Handle(new GetMaterialDownloadQuery(courseId, materialId), CancellationToken.None);
    }

    private sealed class FixedUser(Guid id, string role) : ICurrentUser
    {
        public Guid? UserId => id;

        public bool IsAuthenticated => true;

        public IReadOnlyCollection<string> Roles => [role];

        public bool IsInRole(string name) => name == role;
    }

    /// <summary>Records which keys got a link; no object store is needed for this test.</summary>
    private sealed class LinkOnlyStorage : IFileStorage
    {
        public List<string> Requested { get; } = [];

        public SignedUrl GetReadUrl(string key, string downloadFileName, string contentType, TimeSpan lifetime)
        {
            Requested.Add(key);
            return new SignedUrl(new Uri("https://files.test/" + key), ContentData.Now.Add(lifetime));
        }

        public Task PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task DeleteAsync(string key, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public SignedUrl GetStreamUrl(string key, string contentType, TimeSpan lifetime) =>
            throw new NotSupportedException();

        public Task DeleteByPrefixAsync(string prefix, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
