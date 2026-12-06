using EducationPlatform.Application.Common.Exceptions;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Courses;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EducationPlatform.IntegrationTests.Recordings;

/// <summary>Spec 013 data-model.md "Table <c>SessionRecordings</c>" on PostgreSQL.</summary>
[Collection(PostgresCollection.Name)]
public sealed class SessionRecordingRepositoryTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = ContentData.Now;

    [Fact]
    public async Task Add_ThenGetById_ReadsEveryField()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        Guid recordingId;
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var (courseId, sessionId) = AddSession(context, "Week 3");
            var recording = NewRecording(courseId, sessionId, "EG_add", Now);
            recording.Complete(recording.StorageKeyPrefix + "playlist.m3u8", 90, 1234, Now.AddMinutes(2));
            recordingId = recording.Id;
            await new SessionRecordingRepository(context).AddAsync(recording);
            await context.SaveChangesAsync();
        }

        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var read = await new SessionRecordingRepository(context).GetByIdAsync(recordingId);

            Assert.NotNull(read);
            Assert.Equal(RecordingStatus.Ready, read.Status);
            Assert.Equal("EG_add", read.EgressId);
            Assert.Equal(90, read.DurationSeconds);
            Assert.Equal(1234, read.SizeBytes);
            Assert.Equal(Now, read.StartedAt);
            Assert.Equal(Now.AddMinutes(2), read.EndedAt);
            Assert.EndsWith("playlist.m3u8", read.PlaylistKey);
        }
    }

    [Fact]
    public async Task EgressId_IsUnique_ButSeveralNullsAreAllowed()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var (courseId, sessionId) = AddSession(context);
        context.SessionRecordings.Add(FailedRecording(courseId, sessionId));
        context.SessionRecordings.Add(FailedRecording(courseId, sessionId));
        context.SessionRecordings.Add(NewRecording(courseId, sessionId, "EG_dup", Now));
        await context.SaveChangesAsync();

        context.SessionRecordings.Add(NewRecording(courseId, sessionId, "EG_dup", Now));

        var exception = await Assert.ThrowsAsync<UniqueConstraintViolationException>(() => context.SaveChangesAsync());
        Assert.Contains("IX_SessionRecordings_EgressId", exception.Message);
    }

    [Fact]
    public async Task GetByEgressId_FindsTheRecording()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var (courseId, sessionId) = AddSession(context);
        var recording = NewRecording(courseId, sessionId, "EG_find", Now);
        context.SessionRecordings.Add(recording);
        await context.SaveChangesAsync();

        var repository = new SessionRecordingRepository(context);

        Assert.Equal(recording.Id, (await repository.GetByEgressIdAsync("EG_find"))?.Id);
        Assert.Null(await repository.GetByEgressIdAsync("EG_missing"));
    }

    [Fact]
    public async Task GetBySessionId_SkipsDeletedOnes_AndIsRecordingFollowsTheStatus()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var (courseId, sessionId) = AddSession(context);
        var deleted = FailedRecording(courseId, sessionId);
        deleted.Delete(Now);
        context.SessionRecordings.Add(deleted);
        await context.SaveChangesAsync();

        var repository = new SessionRecordingRepository(context);
        Assert.Null(await repository.GetBySessionIdAsync(sessionId));
        Assert.False(await repository.IsRecordingAsync(sessionId));

        var live = NewRecording(courseId, sessionId, "EG_live", Now.AddMinutes(1));
        context.SessionRecordings.Add(live);
        await context.SaveChangesAsync();

        Assert.Equal(live.Id, (await repository.GetBySessionIdAsync(sessionId))?.Id);
        Assert.True(await repository.IsRecordingAsync(sessionId));

        live.MarkProcessing();
        await context.SaveChangesAsync();

        Assert.False(await repository.IsRecordingAsync(sessionId));
    }

    [Fact]
    public async Task ListByCourse_NewestFirst_WithoutDeletedOrOtherCourses()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var (courseId, first) = AddSession(context, "First");
        var second = AddSessionToCourse(context, courseId, "Second");
        var (otherCourse, otherSession) = AddSession(context, "Other");
        var older = NewRecording(courseId, first, "EG_old", Now.AddDays(-2));
        var newer = NewRecording(courseId, second, "EG_new", Now.AddDays(-1));
        var deleted = FailedRecording(courseId, second);
        deleted.Delete(Now);
        context.SessionRecordings.AddRange(older, newer, deleted, NewRecording(otherCourse, otherSession, "EG_other", Now));
        await context.SaveChangesAsync();

        var list = await new SessionRecordingRepository(context).ListByCourseAsync(courseId);

        Assert.Equal([newer.Id, older.Id], list.Select(item => item.Id));
        Assert.Equal("Second", list[0].SessionTitle);
        Assert.Equal(second, list[0].SessionId);
    }

    [Fact]
    public async Task GetContext_ReturnsTheCourseAndSession()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var (courseId, sessionId) = AddSession(context, "Acids");
        var recording = NewRecording(courseId, sessionId, "EG_ctx", Now);
        context.SessionRecordings.Add(recording);
        await context.SaveChangesAsync();

        var repository = new SessionRecordingRepository(context);
        var found = await repository.GetContextAsync(recording.Id);

        Assert.NotNull(found);
        Assert.Equal(courseId, found.CourseId);
        Assert.Equal(sessionId, found.SessionId);
        Assert.Equal("Acids", found.SessionTitle);
        Assert.Null(await repository.GetContextAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetOpen_ReturnsRecordingAndProcessingOldestFirst()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var (courseId, sessionId) = AddSession(context);
        var oldest = NewRecording(courseId, sessionId, "EG_1", Now.AddHours(-3));
        var processing = NewRecording(courseId, sessionId, "EG_2", Now.AddHours(-2));
        processing.MarkProcessing();
        var ready = NewRecording(courseId, sessionId, "EG_3", Now.AddHours(-4));
        ready.Complete(ready.StorageKeyPrefix + "p.m3u8", 1, 1, Now.AddHours(-3));
        context.SessionRecordings.AddRange(oldest, processing, ready, FailedRecording(courseId, sessionId));
        await context.SaveChangesAsync();

        var repository = new SessionRecordingRepository(context);

        Assert.Equal([oldest.Id, processing.Id], (await repository.GetOpenAsync(10)).Select(item => item.Id));
        Assert.Equal([oldest.Id], (await repository.GetOpenAsync(1)).Select(item => item.Id));
    }

    [Fact]
    public async Task ReadyCheckConstraint_RefusesReadyWithoutThePlaylist()
    {
        await using var context = PostgresFixture.CreateDbContext(await fixture.CreateDatabaseAsync());
        var (courseId, sessionId) = AddSession(context);
        var recording = NewRecording(courseId, sessionId, "EG_check", Now);
        context.SessionRecordings.Add(recording);
        await context.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            context.Database.ExecuteSqlAsync(
                $"UPDATE \"SessionRecordings\" SET \"Status\" = {(int)RecordingStatus.Ready} WHERE \"Id\" = {recording.Id}"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task ConcurrentChanges_TheSecondSaveConflicts()
    {
        var connectionString = await fixture.CreateDatabaseAsync();
        Guid recordingId;
        await using (var context = PostgresFixture.CreateDbContext(connectionString))
        {
            var (courseId, sessionId) = AddSession(context);
            var recording = NewRecording(courseId, sessionId, "EG_race", Now);
            recordingId = recording.Id;
            context.SessionRecordings.Add(recording);
            await context.SaveChangesAsync();
        }

        await using var webhook = PostgresFixture.CreateDbContext(connectionString);
        await using var sweep = PostgresFixture.CreateDbContext(connectionString);
        var fromWebhook = await new SessionRecordingRepository(webhook).GetByIdAsync(recordingId);
        var fromSweep = await new SessionRecordingRepository(sweep).GetByIdAsync(recordingId);

        fromWebhook!.Complete(fromWebhook.StorageKeyPrefix + "p.m3u8", 1, 1, Now.AddMinutes(1));
        await webhook.SaveChangesAsync();

        fromSweep!.Fail("unknown egress", Now.AddMinutes(2));
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => sweep.SaveChangesAsync());
    }

    private static SessionRecording NewRecording(Guid courseId, Guid sessionId, string egressId, DateTimeOffset startedAt)
    {
        var id = Guid.NewGuid();
        return SessionRecording.Start(sessionId, id, $"recordings/{courseId:D}/{sessionId:D}/{id:D}/", egressId, startedAt);
    }

    private static SessionRecording FailedRecording(Guid courseId, Guid sessionId)
    {
        var id = Guid.NewGuid();
        return SessionRecording.StartFailed(sessionId, id, $"recordings/{courseId:D}/{sessionId:D}/{id:D}/", "down", Now);
    }

    private static (Guid CourseId, Guid SessionId) AddSession(EducationPlatformDbContext context, string title = "Session")
    {
        var teacher = ContentData.AddUser(context);
        var course = ContentData.AddCourse(context, teacher.Id);
        return (course.Id, AddSessionToCourse(context, course.Id, title));
    }

    private static Guid AddSessionToCourse(EducationPlatformDbContext context, Guid courseId, string title)
    {
        var session = CourseSession.Create(courseId, title, null, Now.AddDays(1), Now.AddDays(1).AddHours(1), Now.AddDays(-1));
        context.CourseSessions.Add(session);
        return session.Id;
    }
}
