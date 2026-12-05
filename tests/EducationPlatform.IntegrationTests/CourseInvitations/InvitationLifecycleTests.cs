using System.Text.Json;
using EducationPlatform.Application.CourseInvitations;
using EducationPlatform.Application.CourseInvitations.DTO;
using EducationPlatform.Application.CourseInvitations.Interfaces;
using EducationPlatform.Application.CourseInvitations.UseCases.Commands.SendCourseInvitations;
using EducationPlatform.Application.CourseSessions.UseCases.Commands.StartCourseSession;
using EducationPlatform.Application.Courses.UseCases.Commands.ArchiveCourse;
using EducationPlatform.Application.Courses.UseCases.Commands.UnpublishCourse;
using EducationPlatform.Application.Enrollments.UseCases.Commands.EnrollStudent;
using EducationPlatform.Domain.Entities;
using EducationPlatform.Domain.Enums;
using EducationPlatform.Infrastructure.Email;
using EducationPlatform.Infrastructure.Persistence;
using EducationPlatform.Infrastructure.Persistence.Repositories;
using EducationPlatform.IntegrationTests.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EducationPlatform.IntegrationTests.CourseInvitations;

/// <summary>
/// Spec 008 end to end on PostgreSQL through the real handlers: sending (T032), enrolling from an
/// invitation (T048) and the course events that end invitations (T071, SC-003).
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class InvitationLifecycleTests(PostgresFixture fixture)
{
    // --- T032: sending ---

    [Fact]
    public async Task Send_StoresInvitationsNotificationAndEmails_Together()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var world = await SeedAsync(host);

        var result = await SendAsync(host, world, [world.StudentId], ["new.person@example.com"]);

        Assert.True(result.Succeeded);
        Assert.All(result.Results!, row => Assert.Equal(InvitationOutcome.Invited, row.Outcome));

        await using var check = PostgresFixture.CreateDbContext(host.ConnectionString);
        var invitations = await check.CourseInvitations.ToListAsync();
        Assert.Equal(2, invitations.Count);
        Assert.All(invitations, invitation => Assert.Equal(InvitationStatus.Pending, invitation.Status));

        var notification = await check.Notifications.SingleAsync();
        Assert.Equal(NotificationType.InvitationReceived, notification.Type);
        Assert.Equal(world.StudentId, notification.UserId);

        var emails = await check.OutgoingEmails.OrderBy(email => email.ToAddress).ToListAsync();
        Assert.Equal(["ana@example.com", "new.person@example.com"], emails.Select(email => email.ToAddress));
        Assert.All(emails, email => Assert.Equal("CourseInvitation", email.Template));
    }

    [Fact]
    public async Task ConcurrentSends_ForTheSameStudent_OneInvites_TheOtherIsAConcurrentChange()
    {
        var gate = new Gate();
        using var host = await InvitationTestHost.CreateAsync(fixture, services =>
        {
            services.AddSingleton(gate);
            services.AddScoped<ICourseInvitationRepository>(provider => new GatedRepository(
                new CourseInvitationRepository(provider.GetRequiredService<EducationPlatformDbContext>()),
                provider.GetRequiredService<Gate>()));
        });
        var world = await SeedAsync(host);

        // Both sends check the student before either saves.
        var results = await Task.WhenAll(
            SendAsync(host, world, [world.StudentId], []),
            SendAsync(host, world, [world.StudentId], []));

        Assert.Single(results, result => result.Succeeded && result.Results![0].Outcome == InvitationOutcome.Invited);
        Assert.Single(results, result => result.Error == SendCourseInvitationsError.ConcurrentChange);

        var retry = await SendAsync(host, world, [world.StudentId], []);
        Assert.Equal(InvitationOutcome.AlreadyInvited, Assert.Single(retry.Results!).Outcome);

        // The losing send left nothing behind.
        await using var check = PostgresFixture.CreateDbContext(host.ConnectionString);
        Assert.Equal(1, await check.CourseInvitations.CountAsync());
        Assert.Equal(1, await check.Notifications.CountAsync());
        Assert.Equal(1, await check.OutgoingEmails.CountAsync());
    }

    // FR-007: the token lives in the outbox model only until the email is sent.
    [Fact]
    public async Task Token_IsOnlyInTheOutboxModel_UntilTheEmailIsSent()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var world = await SeedAsync(host);

        var result = await SendAsync(host, world, [], ["new.person@example.com"]);
        var link = Assert.Single(result.Results!).Link!;
        var token = link[(link.IndexOf("invitation=", StringComparison.Ordinal) + "invitation=".Length)..];
        Assert.Equal(InvitationRules.LinkPath(world.CourseId, token), link);

        await using (var check = PostgresFixture.CreateDbContext(host.ConnectionString))
        {
            var email = await check.OutgoingEmails.SingleAsync();
            using var model = JsonDocument.Parse(email.ModelJson!);
            Assert.Equal(link, model.RootElement.GetProperty("invitationPath").GetString());
            Assert.Equal(InvitationTokens.Hash(token), (await check.CourseInvitations.SingleAsync()).TokenHash);
        }

        Assert.Equal(["public.OutgoingEmails.ModelJson"], await ColumnsContainingAsync(host.ConnectionString, token));

        await host.SendDueEmailsAsync();

        await using (var check = PostgresFixture.CreateDbContext(host.ConnectionString))
        {
            var email = await check.OutgoingEmails.SingleAsync();
            Assert.Equal(OutgoingEmailStatus.Sent, email.Status);
            Assert.Null(email.ModelJson);
        }

        Assert.Empty(await ColumnsContainingAsync(host.ConnectionString, token));
    }

    // --- T048: enrolling from an invitation ---

    [Fact]
    public async Task EmailInvitation_EnrollsTheAccountWithThatEmail_AndIsAccepted()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var world = await SeedAsync(host);
        var token = TokenOf(await SendAsync(host, world, [], ["New.Person@example.com"]));
        var newcomer = await host.UserAsync("new.person@example.com", "Student", "Newcomer");

        var result = await EnrollAsync(host, newcomer, world.CourseId, token);

        Assert.True(result.Succeeded);
        await using var check = PostgresFixture.CreateDbContext(host.ConnectionString);
        Assert.Equal(EnrollmentStatus.Active, (await check.Enrollments.SingleAsync(e => e.StudentId == newcomer)).Status);
        var invitation = await check.CourseInvitations.SingleAsync();
        Assert.Equal(InvitationStatus.Accepted, invitation.Status);
        Assert.Equal(host.Clock.Now, invitation.RespondedAt);
    }

    [Fact]
    public async Task RemovedStudent_InvitedAgain_EnrollsAndTheBlockIsGone()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var world = await SeedAsync(host);
        await NotificationSeed.SaveAsync(host.ConnectionString, context =>
        {
            var enrollment = Enrollment.Create(world.CourseId, world.StudentId, host.Clock.Now.AddDays(-5));
            enrollment.RemoveByStaff(world.TeacherId, host.Clock.Now.AddDays(-1));
            context.Enrollments.Add(enrollment);
            return Task.CompletedTask;
        });
        Assert.Equal(EnrollStudentError.RemovedByStaff, (await EnrollAsync(host, world.StudentId, world.CourseId, null)).Error);

        await SendAsync(host, world, [world.StudentId], []);
        var result = await EnrollAsync(host, world.StudentId, world.CourseId, null);

        Assert.True(result.Succeeded);
        await using var check = PostgresFixture.CreateDbContext(host.ConnectionString);
        var enrollment = await check.Enrollments.SingleAsync();
        Assert.Equal(EnrollmentStatus.Active, enrollment.Status);
        Assert.False(enrollment.IsBlocked);
        Assert.Equal(InvitationStatus.Accepted, (await check.CourseInvitations.SingleAsync()).Status);
    }

    [Fact]
    public async Task AnotherAccount_WithTheToken_IsForAnotherUser()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var world = await SeedAsync(host);
        var token = TokenOf(await SendAsync(host, world, [world.StudentId], []));
        var other = await host.UserAsync("bob@example.com", "Student", "Bob");

        var result = await EnrollAsync(host, other, world.CourseId, token);

        Assert.Equal(EnrollStudentError.InvitationForAnotherUser, result.Error);
        await using var check = PostgresFixture.CreateDbContext(host.ConnectionString);
        Assert.Equal(InvitationStatus.Pending, (await check.CourseInvitations.SingleAsync()).Status);
        Assert.Equal(0, await check.Enrollments.CountAsync());
    }

    // --- T071: course events end invitations (SC-003) ---

    [Fact]
    public async Task Unpublish_RevokesEveryPendingInvitation_AndRepublishingDoesNotRestoreThem()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var world = await SeedAsync(host);
        var tokens = Tokens(await SendAsync(host, world, [world.StudentId], ["new.person@example.com"]));

        var unpublished = await host.RunAsync<UnpublishCourseCommandHandler, UnpublishCourseResult>(
            new Caller(world.TeacherId, "Teacher"),
            handler => handler.Handle(new UnpublishCourseCommand(world.CourseId), CancellationToken.None));
        Assert.True(unpublished.Succeeded);
        await AssertAllAsync(host, InvitationStatus.Revoked);

        Assert.Equal(SendCourseInvitationsError.CourseNotPublished, (await SendAsync(host, world, [world.StudentId], [])).Error);

        await NotificationSeed.SaveAsync(host.ConnectionString, async context =>
            (await context.Courses.SingleAsync(course => course.Id == world.CourseId)).Publish(host.Clock.Now));
        await AssertAllAsync(host, InvitationStatus.Revoked);

        // Each token used by its own recipient.
        var newcomer = await host.UserAsync("new.person@example.com", "Student", "Newcomer");
        Assert.Equal(EnrollStudentError.InvitationNotValid, (await EnrollAsync(host, world.StudentId, world.CourseId, tokens[0])).Error);
        Assert.Equal(EnrollStudentError.InvitationNotValid, (await EnrollAsync(host, newcomer, world.CourseId, tokens[1])).Error);
    }

    [Fact]
    public async Task Archive_RevokesEveryPendingInvitation()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var world = await SeedAsync(host);
        await SendAsync(host, world, [world.StudentId], ["new.person@example.com"]);

        var archived = await host.RunAsync<ArchiveCourseCommandHandler, ArchiveCourseResult>(
            new Caller(world.TeacherId, "Teacher"),
            handler => handler.Handle(new ArchiveCourseCommand(world.CourseId), CancellationToken.None));

        Assert.True(archived.Succeeded);
        await AssertAllAsync(host, InvitationStatus.Revoked);
    }

    [Fact]
    public async Task FirstSessionStart_ExpiresEveryPendingInvitation()
    {
        using var host = await InvitationTestHost.CreateAsync(fixture);
        var world = await SeedAsync(host);
        var tokens = Tokens(await SendAsync(host, world, [world.StudentId], ["new.person@example.com"]));
        var session = await NotificationSeed.SessionAsync(host.ConnectionString, world.CourseId, host.Clock.Now.AddMinutes(10));

        var started = await host.RunAsync<StartCourseSessionCommandHandler, StartCourseSessionResult>(
            new Caller(world.TeacherId, "Teacher"),
            handler => handler.Handle(new StartCourseSessionCommand(world.CourseId, session.Id), CancellationToken.None));

        Assert.True(started.Succeeded);
        await AssertAllAsync(host, InvitationStatus.Expired);
        Assert.Equal(SendCourseInvitationsError.CourseStarted, (await SendAsync(host, world, [world.StudentId], [])).Error);
        Assert.Equal(
            EnrollStudentError.InvitationNotValid,
            (await EnrollAsync(host, world.StudentId, world.CourseId, tokens[0])).Error);
    }

    private static async Task<World> SeedAsync(InvitationTestHost host)
    {
        var teacherId = await host.UserAsync("ion@example.com", "Teacher", "Ion Teacher");
        var studentId = await host.UserAsync("ana@example.com", "Student", "Ana");
        var course = await NotificationSeed.PublishedCourseAsync(host.ConnectionString, teacherId, host.Clock.Now);
        return new World(teacherId, studentId, course.Id);
    }

    private static Task<SendCourseInvitationsResult> SendAsync(
        InvitationTestHost host, World world, Guid[] studentIds, string[] emails) =>
        host.RunAsync<SendCourseInvitationsCommandHandler, SendCourseInvitationsResult>(
            new Caller(world.TeacherId, "Teacher"),
            handler => handler.Handle(new SendCourseInvitationsCommand(world.CourseId, studentIds, emails), CancellationToken.None));

    private static Task<EnrollStudentResult> EnrollAsync(InvitationTestHost host, Guid studentId, Guid courseId, string? token) =>
        host.RunAsync<EnrollStudentCommandHandler, EnrollStudentResult>(
            new Caller(studentId, "Student"),
            handler => handler.Handle(new EnrollStudentCommand(courseId, token), CancellationToken.None));

    private static string TokenOf(SendCourseInvitationsResult result) => Tokens(result).Single();

    private static List<string> Tokens(SendCourseInvitationsResult result) =>
        result.Results!
            .Select(row => row.Link!)
            .Select(link => link[(link.IndexOf("invitation=", StringComparison.Ordinal) + "invitation=".Length)..])
            .ToList();

    private static async Task AssertAllAsync(InvitationTestHost host, InvitationStatus status)
    {
        await using var check = PostgresFixture.CreateDbContext(host.ConnectionString);
        var invitations = await check.CourseInvitations.ToListAsync();
        Assert.NotEmpty(invitations);
        Assert.All(invitations, invitation =>
        {
            Assert.Equal(status, invitation.Status);
            Assert.Equal(host.Clock.Now, invitation.RespondedAt);
        });
    }

    /// <summary>Every text column, in any schema, whose value contains <paramref name="text"/>.</summary>
    private static async Task<List<string>> ColumnsContainingAsync(string connectionString, string text)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        var columns = new List<(string Schema, string Table, string Column)>();
        await using (var command = new NpgsqlCommand(
                         """
                         SELECT c.table_schema, c.table_name, c.column_name
                         FROM information_schema.columns c
                         JOIN information_schema.tables t
                           ON t.table_schema = c.table_schema AND t.table_name = c.table_name
                         WHERE t.table_type = 'BASE TABLE'
                           AND c.table_schema NOT IN ('pg_catalog', 'information_schema')
                           AND c.data_type IN ('text', 'character varying', 'character', 'json', 'jsonb')
                         """,
                         connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                columns.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
            }
        }

        var hits = new List<string>();
        foreach (var (schema, table, column) in columns)
        {
            await using var command = new NpgsqlCommand(
                $"""SELECT count(*) FROM "{schema}"."{table}" WHERE strpos("{column}"::text, @text) > 0""",
                connection);
            command.Parameters.AddWithValue("text", text);
            if ((long)(await command.ExecuteScalarAsync())! > 0)
            {
                hits.Add($"{schema}.{table}.{column}");
            }
        }

        return hits;
    }

    private sealed record World(Guid TeacherId, Guid StudentId, Guid CourseId);

    /// <summary>Holds each send at the daily-limit count, after it checked its targets, until two arrived.</summary>
    private sealed class Gate
    {
        private readonly TaskCompletionSource both = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int arrived;

        public Task ArriveAsync()
        {
            if (Interlocked.Increment(ref arrived) >= 2)
            {
                both.TrySetResult();
            }

            return both.Task.WaitAsync(TimeSpan.FromSeconds(30));
        }
    }

    private sealed class GatedRepository(CourseInvitationRepository inner, Gate gate) : ICourseInvitationRepository
    {
        public void Add(CourseInvitation invitation) => inner.Add(invitation);

        public Task<InvitationWithCourse?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
            inner.GetByTokenHashAsync(tokenHash, cancellationToken);

        public Task<InvitationWithCourse?> GetByIdAsync(Guid invitationId, CancellationToken cancellationToken = default) =>
            inner.GetByIdAsync(invitationId, cancellationToken);

        public Task<IReadOnlyList<CourseInvitation>> GetPendingByCourseForUpdateAsync(Guid courseId, CancellationToken cancellationToken = default) =>
            inner.GetPendingByCourseForUpdateAsync(courseId, cancellationToken);

        public async Task<int> CountCreatedSinceAsync(Guid courseId, DateTimeOffset since, CancellationToken cancellationToken = default)
        {
            await gate.ArriveAsync();
            return await inner.CountCreatedSinceAsync(courseId, since, cancellationToken);
        }

        public Task<IReadOnlyList<CourseInvitation>> GetForTargetsAsync(
            Guid courseId, IReadOnlyCollection<Guid> studentIds, IReadOnlyCollection<string> emails, CancellationToken cancellationToken = default) =>
            inner.GetForTargetsAsync(courseId, studentIds, emails, cancellationToken);

        public Task<CourseInvitation?> FindPendingForUserAsync(
            Guid courseId, Guid userId, string? normalizedEmail, CancellationToken cancellationToken = default) =>
            inner.FindPendingForUserAsync(courseId, userId, normalizedEmail, cancellationToken);

        public Task<(IReadOnlyList<CourseInvitation> Items, int TotalCount)> ListByCourseAsync(
            Guid courseId, IReadOnlyCollection<InvitationStatus>? storedStatuses, int pageNumber, int pageSize, CancellationToken cancellationToken = default) =>
            inner.ListByCourseAsync(courseId, storedStatuses, pageNumber, pageSize, cancellationToken);

        public Task<IReadOnlyList<InvitationWithCourse>> ListPendingForUserAsync(
            Guid userId, string? normalizedEmail, int max, CancellationToken cancellationToken = default) =>
            inner.ListPendingForUserAsync(userId, normalizedEmail, max, cancellationToken);
    }
}
